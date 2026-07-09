import pytest
from decimal import Decimal
from src.db.models import RetailCustomer, WholesaleCustomer, Tenant, FiscalYear
from src.services.customer_service import (
    create_invoice_with_validation,
    create_receipt_with_validation,
    CustomerValidationError
)

def test_exclusive_customer_validation(db):
    tenant = db.query(Tenant).first()
    fy = db.query(FiscalYear).first()

    # Create one retail customer and one wholesale customer
    retail_cust = RetailCustomer(TenantID=tenant.TenantID, CustomerName="John Retail")
    wholesale_cust = WholesaleCustomer(
        TenantID=tenant.TenantID,
        CompanyName="Acme Corp B2B",
        PAN_VAT_Number="123456789"
    )
    db.add_all([retail_cust, wholesale_cust])
    db.commit()

    # 1. Test Retail Invoice (Valid)
    invoice_data_retail = {
        "TenantID": tenant.TenantID,
        "InvoiceNumber": "INV-RET-01",
        "CustomerType": "Retail",
        "RetailCustomerID": retail_cust.CustomerID,
        "WholesaleCustomerID": None,
        "FiscalYearID": fy.FiscalYearID,
        "GrandTotal": Decimal("100.00")
    }
    invoice_ret = create_invoice_with_validation(db, invoice_data_retail)
    assert invoice_ret.InvoiceID is not None
    assert invoice_ret.CustomerType == "Retail"

    # 2. Test Wholesale Invoice (Valid)
    invoice_data_wholesale = {
        "TenantID": tenant.TenantID,
        "InvoiceNumber": "INV-WHL-01",
        "CustomerType": "Wholesale",
        "RetailCustomerID": None,
        "WholesaleCustomerID": wholesale_cust.CustomerID,
        "FiscalYearID": fy.FiscalYearID,
        "GrandTotal": Decimal("500.00")
    }
    invoice_whl = create_invoice_with_validation(db, invoice_data_wholesale)
    assert invoice_whl.InvoiceID is not None
    assert invoice_whl.CustomerType == "Wholesale"

    # 3. Test Invalid: Both customer IDs populated
    invalid_invoice_both = {
        "TenantID": tenant.TenantID,
        "InvoiceNumber": "INV-ERR-01",
        "CustomerType": "Retail",
        "RetailCustomerID": retail_cust.CustomerID,
        "WholesaleCustomerID": wholesale_cust.CustomerID,
        "FiscalYearID": fy.FiscalYearID,
        "GrandTotal": Decimal("100.00")
    }
    with pytest.raises(CustomerValidationError) as exc:
        create_invoice_with_validation(db, invalid_invoice_both)
    assert "exclusive OR" in str(exc.value)

    # 4. Test Invalid: Missing retail customer ID for Retail CustomerType
    invalid_invoice_missing_retail = {
        "TenantID": tenant.TenantID,
        "InvoiceNumber": "INV-ERR-02",
        "CustomerType": "Retail",
        "RetailCustomerID": None,
        "WholesaleCustomerID": None,
        "FiscalYearID": fy.FiscalYearID,
        "GrandTotal": Decimal("100.00")
    }
    with pytest.raises(CustomerValidationError) as exc:
        create_invoice_with_validation(db, invalid_invoice_missing_retail)
    assert "RetailCustomerID must be populated" in str(exc.value)

    # 5. Test Invalid Customer Type
    invalid_invoice_type = {
        "TenantID": tenant.TenantID,
        "InvoiceNumber": "INV-ERR-03",
        "CustomerType": "ECommerce",
        "RetailCustomerID": retail_cust.CustomerID,
        "WholesaleCustomerID": None,
        "FiscalYearID": fy.FiscalYearID,
        "GrandTotal": Decimal("100.00")
    }
    with pytest.raises(CustomerValidationError) as exc:
        create_invoice_with_validation(db, invalid_invoice_type)
    assert "Invalid CustomerType" in str(exc.value)


def test_exclusive_customer_receipt_validation(db):
    tenant = db.query(Tenant).first()

    retail_cust = RetailCustomer(TenantID=tenant.TenantID, CustomerName="Jane Retail")
    wholesale_cust = WholesaleCustomer(
        TenantID=tenant.TenantID,
        CompanyName="Apex B2B",
        PAN_VAT_Number="987654321"
    )
    db.add_all([retail_cust, wholesale_cust])
    db.commit()

    # Valid Retail Receipt
    receipt_data_retail = {
        "TenantID": tenant.TenantID,
        "CustomerType": "Retail",
        "RetailCustomerID": retail_cust.CustomerID,
        "WholesaleCustomerID": None,
        "AmountReceived": Decimal("50.00")
    }
    rcpt = create_receipt_with_validation(db, receipt_data_retail)
    assert rcpt.ReceiptID is not None

    # Invalid Wholesale Receipt (Wholesale type, but WholesaleCustomerID is null)
    invalid_receipt = {
        "TenantID": tenant.TenantID,
        "CustomerType": "Wholesale",
        "RetailCustomerID": None,
        "WholesaleCustomerID": None,
        "AmountReceived": Decimal("100.00")
    }
    with pytest.raises(CustomerValidationError) as exc:
        create_receipt_with_validation(db, invalid_receipt)
    assert "WholesaleCustomerID must be populated" in str(exc.value)
