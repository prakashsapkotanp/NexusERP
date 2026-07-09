from datetime import datetime
from decimal import Decimal
from sqlalchemy.orm import Session
from src.db.models import (
    VendorDeposit, VendorDepositApplication, VendorPurchase, Vendor,
    CustomerReceipt, RetailCustomer, WholesaleCustomer, SalesInvoice
)
from src.services.customer_service import validate_exclusive_customer

def create_vendor_deposit(
    db: Session,
    tenant_id: int,
    vendor_id: int,
    amount: Decimal,
    payment_method: str,
    transaction_reference: str = None,
    notes: str = None
) -> VendorDeposit:
    """
    Creates a VendorDeposit, decreases Vendor's net OutstandingBalance,
    and automatically applies the deposit to any unpaid VendorPurchases (bills).
    """
    vendor = db.query(Vendor).filter_by(VendorID=vendor_id).first()
    if not vendor:
        raise ValueError(f"Vendor {vendor_id} not found.")

    # Create the Deposit
    deposit = VendorDeposit(
        TenantID=tenant_id,
        VendorID=vendor_id,
        Amount=amount,
        AppliedAmount=Decimal("0.00"),
        RemainingAmount=amount,
        PaymentMethod=payment_method,
        TransactionReference=transaction_reference,
        DepositDate=datetime.utcnow(),
        Notes=notes
    )
    db.add(deposit)
    db.flush()

    vendor.OutstandingBalance = (vendor.OutstandingBalance or Decimal("0.00")) - amount

    # Auto-apply this deposit to unpaid vendor purchases (oldest first)
    unpaid_purchases = db.query(VendorPurchase).filter(
        VendorPurchase.VendorID == vendor_id,
        VendorPurchase.TotalAmount > VendorPurchase.AmountPaid
    ).order_by(VendorPurchase.PurchaseDate.asc()).all()

    remaining_dep = amount
    for pur in unpaid_purchases:
        if remaining_dep <= 0:
            break

        unpaid_amt = pur.TotalAmount - pur.AmountPaid
        applied_amt = min(unpaid_amt, remaining_dep)

        pur.AmountPaid += applied_amt
        deposit.AppliedAmount += applied_amt
        deposit.RemainingAmount = deposit.Amount - deposit.AppliedAmount
        remaining_dep -= applied_amt

        # Record application
        app = VendorDepositApplication(
            DepositID=deposit.DepositID,
            PurchaseID=pur.PurchaseID,
            AppliedAmount=applied_amt,
            AppliedDate=datetime.utcnow()
        )
        db.add(app)

    db.commit()
    db.refresh(deposit)
    db.refresh(vendor)
    return deposit


def create_customer_receipt(
    db: Session,
    tenant_id: int,
    customer_type: str,  # 'Retail' or 'Wholesale'
    retail_customer_id: int = None,
    wholesale_customer_id: int = None,
    amount_received: Decimal = Decimal("0.00"),
    payment_method: str = "Cash",
    transaction_reference: str = None,
    notes: str = None
) -> CustomerReceipt:
    """
    Creates a CustomerReceipt, validates exclusive customer XOR relationship,
    reduces customer's OutstandingBalance, and auto-allocates to unpaid SalesInvoices.
    """
    validate_exclusive_customer(customer_type, retail_customer_id, wholesale_customer_id)

    receipt = CustomerReceipt(
        TenantID=tenant_id,
        CustomerType=customer_type,
        RetailCustomerID=retail_customer_id,
        WholesaleCustomerID=wholesale_customer_id,
        AmountReceived=amount_received,
        PaymentMethod=payment_method,
        TransactionReference=transaction_reference,
        ReceiptDate=datetime.utcnow(),
        Notes=notes
    )
    db.add(receipt)
    db.flush()

    if customer_type == "Retail" and retail_customer_id:
        cust = db.query(RetailCustomer).filter_by(CustomerID=retail_customer_id).first()
        if cust:
            cust.OutstandingBalance = (cust.OutstandingBalance or Decimal("0.00")) - amount_received
    elif customer_type == "Wholesale" and wholesale_customer_id:
        cust = db.query(WholesaleCustomer).filter_by(CustomerID=wholesale_customer_id).first()
        if cust:
            cust.OutstandingBalance = (cust.OutstandingBalance or Decimal("0.00")) - amount_received

    # Auto-allocate payment to unpaid customer invoices (oldest first)
    if customer_type == "Retail" and retail_customer_id:
        unpaid_invoices = db.query(SalesInvoice).filter(
            SalesInvoice.RetailCustomerID == retail_customer_id
        ).order_by(SalesInvoice.InvoiceDate.asc()).all()
    elif customer_type == "Wholesale" and wholesale_customer_id:
        unpaid_invoices = db.query(SalesInvoice).filter(
            SalesInvoice.WholesaleCustomerID == wholesale_customer_id
        ).order_by(SalesInvoice.InvoiceDate.asc()).all()
    else:
        unpaid_invoices = []

    remaining_rec = amount_received
    for inv in unpaid_invoices:
        if remaining_rec <= 0:
            break

        if inv.PaymentStatus in ["Unpaid", "Partially Paid"]:
            if remaining_rec >= inv.GrandTotal:
                inv.PaymentStatus = "Paid"
                remaining_rec -= inv.GrandTotal
            else:
                inv.PaymentStatus = "Partially Paid"
                remaining_rec = Decimal("0.00")

    db.commit()
    db.refresh(receipt)
    return receipt
