from datetime import datetime
from decimal import Decimal
from sqlalchemy.orm import Session
from src.db.models import (
    SalesInvoice, InvoiceItem, Item, MST_TaxationSubGroup, FiscalYear,
    RetailCustomer, WholesaleCustomer, LedgerAccount, AccountingVoucher, VoucherEntry
)
from src.services.customer_service import validate_exclusive_customer
from src.services.inventory_service import record_stock_movement

def get_or_create_ledger_account(db: Session, tenant_id: int, name: str, acct_type: str) -> LedgerAccount:
    acct = db.query(LedgerAccount).filter_by(TenantID=tenant_id, AccountName=name).first()
    if not acct:
        acct = LedgerAccount(TenantID=tenant_id, AccountName=name, AccountType=acct_type)
        db.add(acct)
        db.flush()
    return acct

def create_sales_invoice(
    db: Session,
    tenant_id: int,
    invoice_number: str,
    customer_type: str,  # 'Retail' or 'Wholesale'
    retail_customer_id: int = None,
    wholesale_customer_id: int = None,
    store_id: int = None,
    sales_channel: str = "POS",
    bill_discount_type: str = None,  # 'Percentage', 'Flat'
    bill_discount_value: Decimal = None,
    items_list: list = None,  # [{"item_id": int, "quantity": int, "unit_price": Decimal, "discount_type": str, "discount_value": Decimal}]
    fiscal_year_id: int = None,
    amount_paid: Decimal = Decimal("0.00"),
    created_by: int = None
) -> SalesInvoice:
    """
    Creates a SalesInvoice with item-level and bill-level discounts,
    updates customer outstanding balances, updates stock levels,
    and auto-generates consolidated accounting vouchers.
    """
    if items_list is None:
        items_list = []

    # 1. Validate customer XOR relationship
    validate_exclusive_customer(customer_type, retail_customer_id, wholesale_customer_id)

    # Resolve fiscal year if not provided
    if fiscal_year_id is None:
        fy = db.query(FiscalYear).filter_by(TenantID=tenant_id, IsActive=True).first()
        if not fy:
            raise ValueError("No active FiscalYear found for this tenant.")
        fiscal_year_id = fy.FiscalYearID

    # 2. Calculate item-level discounts and total amount
    item_details = []
    subtotal = Decimal("0.00")

    for it in items_list:
        item_obj = db.query(Item).filter_by(ItemID=it["item_id"]).first()
        if not item_obj:
            raise ValueError(f"Item with ID {it['item_id']} not found.")

        qty = it["quantity"]
        unit_price = Decimal(it.get("unit_price") or item_obj.UnitPrice)

        disc_type = it.get("discount_type")
        disc_val = Decimal(it.get("discount_value") or "0.00")
        disc_amount = Decimal("0.00")

        line_gross = Decimal(qty) * unit_price

        if disc_type == "Percentage":
            disc_amount = line_gross * (disc_val / Decimal("100.00"))
        elif disc_type == "Flat":
            disc_amount = disc_val

        line_total = line_gross - disc_amount
        subtotal += line_total

        tax_rate = Decimal("0.00")
        if item_obj.TaxationSubGroupID:
            subgroup = db.query(MST_TaxationSubGroup).filter_by(TaxationSubGroupId=item_obj.TaxationSubGroupID).first()
            if subgroup and not subgroup.IsTaxExempt:
                tax_rate = Decimal(subgroup.TaxationRate or "0.00")

        item_details.append({
            "item_id": it["item_id"],
            "qty": qty,
            "unit_price": unit_price,
            "disc_type": disc_type,
            "disc_val": disc_val,
            "disc_amount": disc_amount,
            "line_total": line_total,
            "tax_rate": tax_rate
        })

    # 3. Calculate bill-level discounts
    bill_disc_amount = Decimal("0.00")
    bill_disc_val = Decimal(bill_discount_value or "0.00")
    if bill_discount_type == "Percentage":
        bill_disc_amount = subtotal * (bill_disc_val / Decimal("100.00"))
    elif bill_discount_type == "Flat":
        bill_disc_amount = bill_disc_val

    bill_disc_amount = min(bill_disc_amount, subtotal)

    # 4. Proportional tax calculation
    total_tax = Decimal("0.00")
    for detail in item_details:
        proportion = Decimal("1.00")
        if subtotal > 0:
            proportion = detail["line_total"] / subtotal

        allocated_bill_discount = bill_disc_amount * proportion
        taxable_value = detail["line_total"] - allocated_bill_discount
        taxable_value = max(taxable_value, Decimal("0.00"))

        line_tax = taxable_value * (detail["tax_rate"] / Decimal("100.00"))
        total_tax += line_tax

    grand_total = subtotal - bill_disc_amount + total_tax

    payment_status = "Unpaid"
    if amount_paid >= grand_total:
        payment_status = "Paid"
    elif amount_paid > 0:
        payment_status = "Partially Paid"

    # 5. Create SalesInvoice
    invoice = SalesInvoice(
        TenantID=tenant_id,
        InvoiceNumber=invoice_number,
        CustomerType=customer_type,
        RetailCustomerID=retail_customer_id,
        WholesaleCustomerID=wholesale_customer_id,
        InvoiceDate=datetime.utcnow(),
        SalesChannel=sales_channel,
        SubTotal=subtotal,
        BillDiscountType=bill_discount_type,
        BillDiscountValue=bill_discount_value,
        BillDiscountAmount=bill_disc_amount,
        TaxAmount=total_tax,
        GrandTotal=grand_total,
        PaymentStatus=payment_status,
        FiscalYearID=fiscal_year_id
    )
    db.add(invoice)
    db.flush()

    # 6. Create InvoiceItems and trigger Stock movement
    for detail in item_details:
        inv_item = InvoiceItem(
            InvoiceID=invoice.InvoiceID,
            ItemID=detail["item_id"],
            Quantity=detail["qty"],
            UnitPrice=detail["unit_price"],
            ItemDiscountType=detail["disc_type"],
            ItemDiscountValue=detail["disc_val"],
            ItemDiscountAmount=detail["disc_amount"],
            TotalAmount=detail["line_total"]
        )
        db.add(inv_item)

        if store_id:
            record_stock_movement(
                db=db,
                tenant_id=tenant_id,
                item_id=detail["item_id"],
                store_id=store_id,
                transaction_type="Sale",
                in_qty=0,
                out_qty=detail["qty"],
                unit_cost=detail["unit_price"],
                reference_type="SalesInvoice",
                reference_id=invoice.InvoiceID,
                remarks=f"Sale Invoice: {invoice_number}",
                created_by=created_by
            )

    # 7. Update Customer outstanding balance
    unpaid_balance = grand_total - amount_paid
    if customer_type == "Retail" and retail_customer_id:
        cust = db.query(RetailCustomer).filter_by(CustomerID=retail_customer_id).first()
        if cust:
            cust.OutstandingBalance = (cust.OutstandingBalance or Decimal("0.00")) + unpaid_balance
    elif customer_type == "Wholesale" and wholesale_customer_id:
        cust = db.query(WholesaleCustomer).filter_by(CustomerID=wholesale_customer_id).first()
        if cust:
            cust.OutstandingBalance = (cust.OutstandingBalance or Decimal("0.00")) + unpaid_balance

    # 8. Auto-generate Accounting Voucher
    rec_acct_name = "Accounts Receivable" if unpaid_balance > 0 else "Cash/Bank"
    rec_acct = get_or_create_ledger_account(db, tenant_id, rec_acct_name, "Asset")
    sales_acct = get_or_create_ledger_account(db, tenant_id, "Sales Income", "Income")
    tax_acct = get_or_create_ledger_account(db, tenant_id, "VAT Payable", "Liability")

    voucher = AccountingVoucher(
        TenantID=tenant_id,
        VoucherNumber=f"VCH-SL-{invoice.InvoiceID}",
        VoucherType="Sales",
        VoucherDate=datetime.utcnow(),
        FiscalYearID=fiscal_year_id,
        ReferenceType="SalesInvoice",
        ReferenceID=invoice.InvoiceID,
        TotalDebit=grand_total,
        TotalCredit=grand_total,
        Status="Posted",
        CreatedBy=created_by,
        CreatedAt=datetime.utcnow()
    )
    db.add(voucher)
    db.flush()

    db.add(VoucherEntry(
        VoucherID=voucher.VoucherID,
        LedgerAccountID=rec_acct.LedgerAccountID,
        DebitAmount=grand_total,
        CreditAmount=Decimal("0.00"),
        Narration=f"Debit for sales invoice {invoice_number}"
    ))

    sales_net = subtotal - bill_disc_amount
    db.add(VoucherEntry(
        VoucherID=voucher.VoucherID,
        LedgerAccountID=sales_acct.LedgerAccountID,
        DebitAmount=Decimal("0.00"),
        CreditAmount=sales_net,
        Narration=f"Credit sales income for invoice {invoice_number}"
    ))

    if total_tax > 0:
        db.add(VoucherEntry(
            VoucherID=voucher.VoucherID,
            LedgerAccountID=tax_acct.LedgerAccountID,
            DebitAmount=Decimal("0.00"),
            CreditAmount=total_tax,
            Narration=f"Credit tax payable for invoice {invoice_number}"
        ))

    db.commit()
    db.refresh(invoice)
    return invoice
