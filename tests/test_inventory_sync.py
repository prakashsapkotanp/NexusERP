import pytest
from decimal import Decimal
from src.db.models import Tenant, MST_TaxationSubGroup, Item, Store, Inventory, StockLedger, StockRequisition
from src.services.inventory_service import (
    record_stock_movement,
    create_requisition,
    process_dispatch_transfer,
    InventoryError
)

def test_inventory_caching_and_synchronization(db):
    tenant = db.query(Tenant).first()
    subgroup = db.query(MST_TaxationSubGroup).first()

    # Create an Item
    item = Item(
        TenantID=tenant.TenantID,
        ItemName="Test Item",
        SKU="ITEM-001",
        Category="Electronics",
        UnitPrice=Decimal("150.00"),
        StockLevel=0,
        TaxationSubGroupID=subgroup.TaxationSubGroupId
    )
    db.add(item)

    # Create two Stores
    main_store = Store(TenantID=tenant.TenantID, StoreName="Main Warehouse", StoreRole="Main")
    outlet_store = Store(TenantID=tenant.TenantID, StoreName="Kathmandu Outlet", StoreRole="Outlet")
    db.add_all([main_store, outlet_store])
    db.commit()

    # 1. Record Opening Stock in Main Store
    movement = record_stock_movement(
        db=db,
        tenant_id=tenant.TenantID,
        item_id=item.ItemID,
        store_id=main_store.StoreID,
        transaction_type="OpeningStock",
        in_qty=100,
        out_qty=0,
        unit_cost=Decimal("100.00"),
        remarks="Opening balance"
    )
    db.commit()

    # Verify Ledger row was created
    assert movement.StockLedgerID is not None
    assert movement.BalanceAfter == 100

    # Verify store-level Inventory has been updated
    inv_main = db.query(Inventory).filter_by(StoreID=main_store.StoreID, ItemID=item.ItemID).first()
    assert inv_main is not None
    assert inv_main.Quantity == 100

    # Verify global Item StockLevel cache
    db.refresh(item)
    assert item.StockLevel == 100

    # 2. Record Sale (Outflow) from Main Store
    record_stock_movement(
        db=db,
        tenant_id=tenant.TenantID,
        item_id=item.ItemID,
        store_id=main_store.StoreID,
        transaction_type="Sale",
        in_qty=0,
        out_qty=30,
        unit_cost=Decimal("100.00")
    )
    db.commit()

    db.refresh(inv_main)
    db.refresh(item)
    assert inv_main.Quantity == 70
    assert item.StockLevel == 70

    # Test insufficient stock error
    with pytest.raises(InventoryError) as exc:
        record_stock_movement(
            db=db,
            tenant_id=tenant.TenantID,
            item_id=item.ItemID,
            store_id=main_store.StoreID,
            transaction_type="Sale",
            in_qty=0,
            out_qty=100
        )
    assert "Insufficient stock" in str(exc.value)


def test_multi_store_direct_dispatch_and_requisitions(db):
    tenant = db.query(Tenant).first()
    subgroup = db.query(MST_TaxationSubGroup).first()

    # Create Item & Stores
    item = Item(
        TenantID=tenant.TenantID,
        ItemName="Widget A",
        SKU="WDG-A",
        UnitPrice=Decimal("10.00"),
        TaxationSubGroupID=subgroup.TaxationSubGroupId
    )
    db.add(item)

    main_store = Store(TenantID=tenant.TenantID, StoreName="Main Hub", StoreRole="Main")
    outlet_store = Store(TenantID=tenant.TenantID, StoreName="Outlet Hub", StoreRole="Outlet")
    db.add_all([main_store, outlet_store])
    db.commit()

    # Seed initial stock in Main Hub (100 widgets)
    record_stock_movement(
        db=db,
        tenant_id=tenant.TenantID,
        item_id=item.ItemID,
        store_id=main_store.StoreID,
        transaction_type="OpeningStock",
        in_qty=100,
        out_qty=0
    )
    db.commit()

    # Case A: Standard flow with Requisition
    req = create_requisition(
        db=db,
        tenant_id=tenant.TenantID,
        from_store_id=main_store.StoreID,
        to_store_id=outlet_store.StoreID,
        requested_by=1,
        is_direct_dispatch=False
    )
    assert req.Status == "Pending"
    assert req.IsDirectDispatch is False

    # Process standard transfer against the requisition
    out_led, in_led = process_dispatch_transfer(
        db=db,
        tenant_id=tenant.TenantID,
        item_id=item.ItemID,
        from_store_id=main_store.StoreID,
        to_store_id=outlet_store.StoreID,
        quantity=20,
        unit_cost=Decimal("5.00"),
        requisition_id=req.RequisitionID,
        created_by=1
    )

    db.refresh(req)
    assert req.Status == "Closed"
    assert out_led.TransactionType == "TransferOut"
    assert out_led.OutQty == 20
    assert out_led.RequisitionID == req.RequisitionID
    assert in_led.TransactionType == "TransferIn"
    assert in_led.InQty == 20
    assert in_led.RequisitionID == req.RequisitionID

    # Verify inventory on both stores
    inv_main = db.query(Inventory).filter_by(StoreID=main_store.StoreID, ItemID=item.ItemID).first()
    inv_outlet = db.query(Inventory).filter_by(StoreID=outlet_store.StoreID, ItemID=item.ItemID).first()
    assert inv_main.Quantity == 80
    assert inv_outlet.Quantity == 20
    db.refresh(item)
    assert item.StockLevel == 100  # Global sum remains unchanged

    # Case B: Direct Dispatch bypassing Requisition Flow (requisition has IsDirectDispatch = True)
    direct_req = create_requisition(
        db=db,
        tenant_id=tenant.TenantID,
        from_store_id=main_store.StoreID,
        to_store_id=outlet_store.StoreID,
        requested_by=1,
        is_direct_dispatch=True
    )

    # When direct dispatch, requisition flow is overridden, meaning ledger entry RequisitionID should remain null.
    out_dir, in_dir = process_dispatch_transfer(
        db=db,
        tenant_id=tenant.TenantID,
        item_id=item.ItemID,
        from_store_id=main_store.StoreID,
        to_store_id=outlet_store.StoreID,
        quantity=15,
        unit_cost=Decimal("5.00"),
        requisition_id=direct_req.RequisitionID,
        created_by=1
    )

    db.refresh(direct_req)
    assert direct_req.Status == "Closed"
    # Ensure standard flow was bypassed, so ledger rows have RequisitionID as Null
    assert out_dir.RequisitionID is None
    assert in_dir.RequisitionID is None
    assert out_dir.Remarks == "Direct Dispatch" or "Requisition" in out_dir.Remarks

    # Check final store inventories
    db.refresh(inv_main)
    db.refresh(inv_outlet)
    assert inv_main.Quantity == 65
    assert inv_outlet.Quantity == 35


def test_reconciliation_audit_trail(db):
    tenant = db.query(Tenant).first()
    subgroup = db.query(MST_TaxationSubGroup).first()

    item = Item(
        TenantID=tenant.TenantID,
        ItemName="Widget B",
        SKU="WDG-B",
        TaxationSubGroupID=subgroup.TaxationSubGroupId
    )
    db.add(item)
    main_store = Store(TenantID=tenant.TenantID, StoreName="Central", StoreRole="Main")
    db.add(main_store)
    db.commit()

    # Append events
    record_stock_movement(db, tenant.TenantID, item.ItemID, main_store.StoreID, "OpeningStock", in_qty=50)
    record_stock_movement(db, tenant.TenantID, item.ItemID, main_store.StoreID, "Sale", out_qty=10)
    record_stock_movement(db, tenant.TenantID, item.ItemID, main_store.StoreID, "Sale", out_qty=5)
    db.commit()

    # Fetch all audit movements for Widget B at Central store
    ledger_rows = db.query(StockLedger).filter_by(StoreID=main_store.StoreID, ItemID=item.ItemID).all()
    assert len(ledger_rows) == 3

    # Reconstruct/reconcile history: SUM(InQty) - SUM(OutQty)
    calculated_stock = sum(row.InQty for row in ledger_rows) - sum(row.OutQty for row in ledger_rows)
    inv = db.query(Inventory).filter_by(StoreID=main_store.StoreID, ItemID=item.ItemID).first()
    assert calculated_stock == inv.Quantity
    assert calculated_stock == 35
