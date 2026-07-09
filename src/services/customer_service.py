from sqlalchemy.orm import Session
from src.db.models import SalesInvoice, CustomerReceipt

class CustomerValidationError(ValueError):
    pass

def validate_exclusive_customer(customer_type: str, retail_customer_id: int, wholesale_customer_id: int):
    """
    Validates that exactly one of the nullable foreign keys is populated
    to maintain an exclusive OR relationship based on CustomerType.
    """
    if customer_type not in ["Retail", "Wholesale"]:
        raise CustomerValidationError(f"Invalid CustomerType: {customer_type}. Must be 'Retail' or 'Wholesale'.")

    if customer_type == "Retail":
        if retail_customer_id is None or wholesale_customer_id is not None:
            raise CustomerValidationError("For 'Retail' customer type, RetailCustomerID must be populated and WholesaleCustomerID must be null to maintain exclusive OR relationship.")
    elif customer_type == "Wholesale":
        if wholesale_customer_id is None or retail_customer_id is not None:
            raise CustomerValidationError("For 'Wholesale' customer type, WholesaleCustomerID must be populated and RetailCustomerID must be null to maintain exclusive OR relationship.")

def create_invoice_with_validation(db: Session, invoice_data: dict) -> SalesInvoice:
    """
    Creates a SalesInvoice after validating the exclusive OR customer keys.
    """
    validate_exclusive_customer(
        invoice_data.get("CustomerType"),
        invoice_data.get("RetailCustomerID"),
        invoice_data.get("WholesaleCustomerID")
    )

    invoice = SalesInvoice(**invoice_data)
    db.add(invoice)
    db.commit()
    db.refresh(invoice)
    return invoice

def create_receipt_with_validation(db: Session, receipt_data: dict) -> CustomerReceipt:
    """
    Creates a CustomerReceipt after validating the exclusive OR customer keys.
    """
    validate_exclusive_customer(
        receipt_data.get("CustomerType"),
        receipt_data.get("RetailCustomerID"),
        receipt_data.get("WholesaleCustomerID")
    )

    receipt = CustomerReceipt(**receipt_data)
    db.add(receipt)
    db.commit()
    db.refresh(receipt)
    return receipt
