from datetime import datetime
from decimal import Decimal
from sqlalchemy.orm import Session
from sqlalchemy import func
from src.db.models import Item, Inventory, Store, StockLedger, StockRequisition

class InventoryError(ValueError):
    pass

def record_stock_movement(
    db: Session,
    tenant_id: int,
    item_id: int,
    store_id: int,
    transaction_type: str,  # 'Purchase', 'Sale', 'SalesReturn', 'PurchaseReturn', 'TransferIn', 'TransferOut', 'AdjustmentIn', 'AdjustmentOut', 'OpeningStock'
    in_qty: int = 0,
    out_qty: int = 0,
    unit_cost: Decimal = None,
    related_store_id: int = None,
    requisition_id: int = None,
    reference_type: str = None,
    reference_id: int = None,
    remarks: str = None,
    created_by: int = None,
    transaction_date: datetime = None
) -> StockLedger:
    """
    Central function to record stock movement.
    Appends to StockLedger, updates store-level Inventory, and synchronizes global Items.StockLevel.
    """
    if in_qty < 0 or out_qty < 0:
        raise InventoryError("Quantities cannot be negative.")
    if in_qty == 0 and out_qty == 0:
        raise InventoryError("Either InQty or OutQty must be greater than zero.")
    if in_qty > 0 and out_qty > 0:
        raise InventoryError("Exactly one of InQty or OutQty must be non-zero.")

    # Fetch/Create Store Inventory record
    inventory = db.query(Inventory).filter_by(StoreID=store_id, ItemID=item_id).first()
    if not inventory:
        inventory = Inventory(StoreID=store_id, ItemID=item_id, Quantity=0)
        db.add(inventory)
        db.flush()

    # Check for sufficient stock if it's an outflow
    if out_qty > 0 and inventory.Quantity < out_qty:
        raise InventoryError(f"Insufficient stock in Store {store_id} for Item {item_id}. Current: {inventory.Quantity}, Requested Out: {out_qty}")

    # Calculate balance after this movement
    balance_before = inventory.Quantity
    balance_after = balance_before + in_qty - out_qty

    # Update store inventory quantity
    inventory.Quantity = balance_after

    # Calculate values
    total_val = None
    if unit_cost is not None:
        total_val = Decimal(in_qty or out_qty) * Decimal(unit_cost)

    if transaction_date is None:
        transaction_date = datetime.utcnow()

    # Create Ledger Entry
    ledger_entry = StockLedger(
        TenantID=tenant_id,
        ItemID=item_id,
        StoreID=store_id,
        TransactionType=transaction_type,
        InQty=in_qty,
        OutQty=out_qty,
        UnitCost=unit_cost,
        TotalValue=total_val,
        BalanceAfter=balance_after,
        RelatedStoreID=related_store_id,
        RequisitionID=requisition_id,
        ReferenceType=reference_type,
        ReferenceID=reference_id,
        TransactionDate=transaction_date,
        Remarks=remarks,
        CreatedBy=created_by,
        CreatedAt=datetime.utcnow()
    )
    db.add(ledger_entry)

    # Sync global Item StockLevel cache
    total_stock = db.query(func.sum(Inventory.Quantity)).filter_by(ItemID=item_id).scalar() or 0
    item = db.query(Item).filter_by(ItemID=item_id).first()
    if item:
        item.StockLevel = total_stock

    return ledger_entry


def create_requisition(
    db: Session,
    tenant_id: int,
    from_store_id: int,
    to_store_id: int,
    requested_by: int,
    is_direct_dispatch: bool = False
) -> StockRequisition:
    """
    Creates a new StockRequisition.
    """
    requisition = StockRequisition(
        TenantID=tenant_id,
        FromStoreID=from_store_id,
        ToStoreID=to_store_id,
        RequestedBy=requested_by,
        Status="Pending",
        IsDirectDispatch=is_direct_dispatch,
        RequisitionDate=datetime.utcnow()
    )
    db.add(requisition)
    db.commit()
    db.refresh(requisition)
    return requisition


def process_dispatch_transfer(
    db: Session,
    tenant_id: int,
    item_id: int,
    from_store_id: int,
    to_store_id: int,
    quantity: int,
    unit_cost: Decimal = None,
    requisition_id: int = None,
    created_by: int = None
):
    """
    Dispatches stock from one store to another.
    """
    requisition = None
    remarks = None

    if requisition_id:
        requisition = db.query(StockRequisition).filter_by(RequisitionID=requisition_id).first()
        if not requisition:
            raise InventoryError("Requisition not found.")
        if requisition.Status in ["Closed", "Dispatched"] and not requisition.IsDirectDispatch:
            raise InventoryError(f"Requisition already processed. Status: {requisition.Status}")

        remarks = f"Requisition {requisition_id} Dispatch"
        requisition.Status = "Dispatched"
    else:
        remarks = "Direct Dispatch"

    # Determine if standard flow is bypassed for the requisitionID mapping
    bypass_requisition_id = requisition_id if not (requisition and requisition.IsDirectDispatch) else None

    # 1. Record Outflow at FromStore
    out_entry = record_stock_movement(
        db=db,
        tenant_id=tenant_id,
        item_id=item_id,
        store_id=from_store_id,
        transaction_type="TransferOut",
        in_qty=0,
        out_qty=quantity,
        unit_cost=unit_cost,
        related_store_id=to_store_id,
        requisition_id=bypass_requisition_id,
        reference_type="StockRequisition" if requisition_id else "DirectTransfer",
        reference_id=requisition_id,
        remarks=remarks,
        created_by=created_by
    )

    # 2. Record Inflow at ToStore
    in_entry = record_stock_movement(
        db=db,
        tenant_id=tenant_id,
        item_id=item_id,
        store_id=to_store_id,
        transaction_type="TransferIn",
        in_qty=quantity,
        out_qty=0,
        unit_cost=unit_cost,
        related_store_id=from_store_id,
        requisition_id=bypass_requisition_id,
        reference_type="StockRequisition" if requisition_id else "DirectTransfer",
        reference_id=requisition_id,
        remarks=remarks,
        created_by=created_by
    )

    if requisition:
        requisition.Status = "Closed"

    db.commit()
    return out_entry, in_entry
