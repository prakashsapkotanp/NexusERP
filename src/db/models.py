from datetime import datetime
from sqlalchemy import (
    Column,
    Integer,
    String,
    Date,
    DateTime,
    Numeric,
    Boolean,
    ForeignKey,
    SmallInteger,
)
from sqlalchemy.orm import relationship
from src.db.database import Base

# sqlite does not have TINYINT natively, let's use SmallInteger for compatibility
TinyInteger = SmallInteger


class Tenant(Base):
    __tablename__ = "Tenants"

    TenantID = Column(Integer, primary_key=True, autoincrement=True)
    TenantName = Column(String(100), nullable=False)
    SubdomainOrDomain = Column(String(100), name="Subdomain/Domain")
    CalendarPreference = Column(String(10), default="AD")  # 'BS' or 'AD'
    DefaultTaxationGroupID = Column(Integer, ForeignKey("MST_TaxationGroups.TaxationGroupId"), nullable=True)
    CreatedAt = Column(DateTime, default=datetime.utcnow)

    # Relationships
    default_tax_group = relationship("MST_TaxationGroup", foreign_keys=[DefaultTaxationGroupID])


class DateMap(Base):
    __tablename__ = "DateMap"

    ADDate = Column(Date, primary_key=True)
    BSYear = Column(SmallInteger, nullable=False)
    BSMonth = Column(TinyInteger, nullable=False)
    BSDay = Column(TinyInteger, nullable=False)


class FiscalYear(Base):
    __tablename__ = "FiscalYears"

    FiscalYearID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    FiscalYearCode = Column(String(20), nullable=False)  # e.g. 'FY2082/83'
    CalendarType = Column(String(10), nullable=False)  # 'BS' or 'AD'
    StartDate = Column(Date, nullable=False)
    EndDate = Column(Date, nullable=False)
    IsActive = Column(Boolean, default=True)


class WholesaleCustomer(Base):
    __tablename__ = "WholesaleCustomers"

    CustomerID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    CompanyName = Column(String(150), nullable=False)
    ContactPerson = Column(String(100))
    Phone = Column(String(20))
    Email = Column(String(100))
    PAN_VAT_Number = Column(String(50), nullable=False)  # Required for B2B billing
    CreditTermsDays = Column(Integer, nullable=True)
    OutstandingBalance = Column(Numeric(18, 2), default=0.00)
    CreatedAt = Column(DateTime, default=datetime.utcnow)


class RetailCustomer(Base):
    __tablename__ = "RetailCustomers"

    CustomerID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    CustomerName = Column(String(150), nullable=False)
    Phone = Column(String(20))
    Email = Column(String(100))
    OutstandingBalance = Column(Numeric(18, 2), default=0.00)
    CreatedAt = Column(DateTime, default=datetime.utcnow)


class Vendor(Base):
    __tablename__ = "Vendors"

    VendorID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    VendorName = Column(String(150), nullable=False)
    ContactPerson = Column(String(100))
    Phone = Column(String(20))
    OutstandingBalance = Column(Numeric(18, 2), default=0.00)
    CreatedAt = Column(DateTime, default=datetime.utcnow)


class Item(Base):
    __tablename__ = "Items"

    ItemID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    ItemName = Column(String(150), nullable=False)
    SKU = Column(String(50), nullable=False)  # Unique per Tenant
    Category = Column(String(100))
    UnitPrice = Column(Numeric(18, 2), default=0.00)
    StockLevel = Column(Integer, default=0)  # global derived cache
    TaxationSubGroupID = Column(Integer, ForeignKey("MST_TaxationSubGroups.TaxationSubGroupId"), nullable=False)

    tax_subgroup = relationship("MST_TaxationSubGroup")


class Store(Base):
    __tablename__ = "Stores"

    StoreID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    StoreName = Column(String(100), nullable=False)
    StoreRole = Column(String(20), nullable=False)  # 'Main' or 'Outlet'
    Location = Column(String(255))


class Inventory(Base):
    __tablename__ = "Inventory"

    InventoryID = Column(Integer, primary_key=True, autoincrement=True)
    StoreID = Column(Integer, ForeignKey("Stores.StoreID"), nullable=False)
    ItemID = Column(Integer, ForeignKey("Items.ItemID"), nullable=False)
    Quantity = Column(Integer, default=0)

    store = relationship("Store")
    item = relationship("Item")


class StockRequisition(Base):
    __tablename__ = "StockRequisitions"

    RequisitionID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    FromStoreID = Column(Integer, ForeignKey("Stores.StoreID"), nullable=False)
    ToStoreID = Column(Integer, ForeignKey("Stores.StoreID"), nullable=False)
    RequestedBy = Column(Integer)
    RequisitionDate = Column(DateTime, default=datetime.utcnow)
    Status = Column(String(20), default="Pending")  # 'Pending', 'Approved', 'Dispatched', 'Closed'
    IsDirectDispatch = Column(Boolean, default=False)


class StockLedger(Base):
    __tablename__ = "StockLedger"

    StockLedgerID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    ItemID = Column(Integer, ForeignKey("Items.ItemID"), nullable=False)
    StoreID = Column(Integer, ForeignKey("Stores.StoreID"), nullable=False)
    TransactionType = Column(String(30), nullable=False)  # 'Purchase', 'Sale', etc.
    InQty = Column(Integer, default=0)
    OutQty = Column(Integer, default=0)
    UnitCost = Column(Numeric(18, 2), nullable=True)
    TotalValue = Column(Numeric(18, 2), nullable=True)
    BalanceAfter = Column(Integer, nullable=False)
    RelatedStoreID = Column(Integer, ForeignKey("Stores.StoreID"), nullable=True)
    RequisitionID = Column(Integer, ForeignKey("StockRequisitions.RequisitionID"), nullable=True)
    ReferenceType = Column(String(30))
    ReferenceID = Column(Integer)
    TransactionDate = Column(DateTime, default=datetime.utcnow)
    Remarks = Column(String(255))
    CreatedBy = Column(Integer)
    CreatedAt = Column(DateTime, default=datetime.utcnow)


class MST_TaxationType(Base):
    __tablename__ = "MST_TaxationTypes"

    TaxationTypeId = Column(Integer, primary_key=True, autoincrement=True)
    TaxationCode = Column(String(50), nullable=False)
    TaxationTypeName = Column(String(100), nullable=False)
    IsActive = Column(Boolean, default=True)
    CreatedBy = Column(Integer)
    CreatedOn = Column(DateTime, default=datetime.utcnow)


class MST_TaxationGroup(Base):
    __tablename__ = "MST_TaxationGroups"

    TaxationGroupId = Column(Integer, primary_key=True, autoincrement=True)
    TaxationTypeId = Column(Integer, ForeignKey("MST_TaxationTypes.TaxationTypeId"), nullable=False)
    TaxationGroupCode = Column(String(50), nullable=False)
    TaxationGroupName = Column(String(100), nullable=False)
    TaxationGroupDisplayName = Column(String(100))
    DisplaySequence = Column(Integer)
    IsActive = Column(Boolean, default=True)
    CreatedBy = Column(Integer)
    CreatedOn = Column(DateTime, default=datetime.utcnow)


class MST_TaxationSubGroup(Base):
    __tablename__ = "MST_TaxationSubGroups"

    TaxationSubGroupId = Column(Integer, primary_key=True, autoincrement=True)
    TaxationGroupId = Column(Integer, ForeignKey("MST_TaxationGroups.TaxationGroupId"), nullable=False)
    TaxationSubGroupCode = Column(String(50), nullable=False)
    TaxationSubGroupName = Column(String(100), nullable=False)
    TaxationSubGroupDisplayName = Column(String(100))
    DisplaySequence = Column(Integer)
    TaxationRate = Column(Numeric(5, 2), default=0.00)
    IsTaxExempt = Column(Boolean, default=False)
    TaxationValidityStart = Column(DateTime)
    TaxationValidityEnd = Column(DateTime)
    Region = Column(String(100), nullable=True)


class GoodsReceipt(Base):
    __tablename__ = "GoodsReceipts"

    GRNID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    VendorID = Column(Integer, ForeignKey("Vendors.VendorID"), nullable=False)
    StoreID = Column(Integer, ForeignKey("Stores.StoreID"), nullable=False)
    PurchaseOrderID = Column(Integer, ForeignKey("PurchaseOrders.POID"), nullable=True)
    ReceiptType = Column(String(20), nullable=False)  # 'Direct' or 'AgainstPO'
    ReceiptDate = Column(DateTime, default=datetime.utcnow)
    TotalAmount = Column(Numeric(18, 2), default=0.00)
    CreatedBy = Column(Integer)
    CreatedAt = Column(DateTime, default=datetime.utcnow)


class GoodsReceiptItem(Base):
    __tablename__ = "GoodsReceiptItems"

    GRNItemID = Column(Integer, primary_key=True, autoincrement=True)
    GRNID = Column(Integer, ForeignKey("GoodsReceipts.GRNID"), nullable=False)
    ItemID = Column(Integer, ForeignKey("Items.ItemID"), nullable=False)
    Quantity = Column(Integer, nullable=False)
    UnitPrice = Column(Numeric(18, 2), nullable=False)
    TotalAmount = Column(Numeric(18, 2), nullable=False)


class PurchaseOrder(Base):
    __tablename__ = "PurchaseOrders"

    POID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    VendorID = Column(Integer, ForeignKey("Vendors.VendorID"), nullable=False)
    PODate = Column(DateTime, default=datetime.utcnow)
    Status = Column(String(20), nullable=False)  # 'AutoGenerated', 'Manual', 'Closed'
    SourceGRNID = Column(Integer, ForeignKey("GoodsReceipts.GRNID"), nullable=True)
    TotalAmount = Column(Numeric(18, 2), default=0.00)


class PurchaseOrderItem(Base):
    __tablename__ = "PurchaseOrderItems"

    POItemID = Column(Integer, primary_key=True, autoincrement=True)
    POID = Column(Integer, ForeignKey("PurchaseOrders.POID"), nullable=False)
    ItemID = Column(Integer, ForeignKey("Items.ItemID"), nullable=False)
    Quantity = Column(Integer, nullable=False)
    UnitPrice = Column(Numeric(18, 2), nullable=False)


class VendorPurchase(Base):
    __tablename__ = "VendorPurchases"

    PurchaseID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    VendorID = Column(Integer, ForeignKey("Vendors.VendorID"), nullable=False)
    GRNID = Column(Integer, ForeignKey("GoodsReceipts.GRNID"), nullable=True)
    PurchaseDate = Column(DateTime, default=datetime.utcnow)
    TotalAmount = Column(Numeric(18, 2), default=0.00)
    AmountPaid = Column(Numeric(18, 2), default=0.00)


class SalesInvoice(Base):
    __tablename__ = "SalesInvoices"

    InvoiceID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    InvoiceNumber = Column(String(50), nullable=False)
    CustomerType = Column(String(20), nullable=False)  # 'Retail' or 'Wholesale'
    RetailCustomerID = Column(Integer, ForeignKey("RetailCustomers.CustomerID"), nullable=True)
    WholesaleCustomerID = Column(Integer, ForeignKey("WholesaleCustomers.CustomerID"), nullable=True)
    InvoiceDate = Column(DateTime, default=datetime.utcnow)
    SalesChannel = Column(String(20), default="POS")  # 'POS', 'Wholesale', 'Online'
    SubTotal = Column(Numeric(18, 2), default=0.00)
    BillDiscountType = Column(String(10), nullable=True)  # 'Percentage' or 'Flat'
    BillDiscountValue = Column(Numeric(18, 2), nullable=True)
    BillDiscountAmount = Column(Numeric(18, 2), default=0.00)
    TaxAmount = Column(Numeric(18, 2), default=0.00)
    GrandTotal = Column(Numeric(18, 2), default=0.00)
    PaymentStatus = Column(String(20), default="Unpaid")  # 'Paid', 'Partially Paid', 'Unpaid'
    FiscalYearID = Column(Integer, ForeignKey("FiscalYears.FiscalYearID"), nullable=False)


class InvoiceItem(Base):
    __tablename__ = "InvoiceItems"

    InvoiceItemID = Column(Integer, primary_key=True, autoincrement=True)
    InvoiceID = Column(Integer, ForeignKey("SalesInvoices.InvoiceID"), nullable=False)
    ItemID = Column(Integer, ForeignKey("Items.ItemID"), nullable=False)
    Quantity = Column(Integer, nullable=False)
    UnitPrice = Column(Numeric(18, 2), nullable=False)
    ItemDiscountType = Column(String(10), nullable=True)  # 'Percentage' or 'Flat'
    ItemDiscountValue = Column(Numeric(18, 2), nullable=True)
    ItemDiscountAmount = Column(Numeric(18, 2), default=0.00)
    TotalAmount = Column(Numeric(18, 2), default=0.00)


class VendorDeposit(Base):
    __tablename__ = "VendorDeposits"

    DepositID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    VendorID = Column(Integer, ForeignKey("Vendors.VendorID"), nullable=False)
    Amount = Column(Numeric(18, 2), default=0.00)
    AppliedAmount = Column(Numeric(18, 2), default=0.00)
    RemainingAmount = Column(Numeric(18, 2), default=0.00)  # Amount - AppliedAmount
    PaymentMethod = Column(String(50))
    TransactionReference = Column(String(100))
    DepositDate = Column(DateTime, default=datetime.utcnow)
    Notes = Column(String(255))


class VendorDepositApplication(Base):
    __tablename__ = "VendorDepositApplications"

    ApplicationID = Column(Integer, primary_key=True, autoincrement=True)
    DepositID = Column(Integer, ForeignKey("VendorDeposits.DepositID"), nullable=False)
    PurchaseID = Column(Integer, ForeignKey("VendorPurchases.PurchaseID"), nullable=False)
    AppliedAmount = Column(Numeric(18, 2), nullable=False)
    AppliedDate = Column(DateTime, default=datetime.utcnow)


class CustomerReceipt(Base):
    __tablename__ = "CustomerReceipts"

    ReceiptID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    CustomerType = Column(String(20), nullable=False)  # 'Retail' or 'Wholesale'
    RetailCustomerID = Column(Integer, ForeignKey("RetailCustomers.CustomerID"), nullable=True)
    WholesaleCustomerID = Column(Integer, ForeignKey("WholesaleCustomers.CustomerID"), nullable=True)
    AmountReceived = Column(Numeric(18, 2), default=0.00)
    PaymentMethod = Column(String(50))
    TransactionReference = Column(String(100))
    ReceiptDate = Column(DateTime, default=datetime.utcnow)
    Notes = Column(String(255))


class LedgerAccount(Base):
    __tablename__ = "LedgerAccounts"

    LedgerAccountID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    AccountName = Column(String(100), nullable=False)
    AccountType = Column(String(30), nullable=False)  # 'Asset', 'Liability', 'Income', 'Expense', 'Equity'
    ParentAccountID = Column(Integer, ForeignKey("LedgerAccounts.LedgerAccountID"), nullable=True)


class AccountingVoucher(Base):
    __tablename__ = "AccountingVouchers"

    VoucherID = Column(Integer, primary_key=True, autoincrement=True)
    TenantID = Column(Integer, ForeignKey("Tenants.TenantID"), nullable=False)
    VoucherNumber = Column(String(50), nullable=False)
    VoucherType = Column(String(20), nullable=False)  # 'Sales', 'Purchase', 'Receipt', 'Payment', 'Journal'
    VoucherDate = Column(DateTime, default=datetime.utcnow)
    FiscalYearID = Column(Integer, ForeignKey("FiscalYears.FiscalYearID"), nullable=False)
    ReferenceType = Column(String(30))
    ReferenceID = Column(Integer)
    TotalDebit = Column(Numeric(18, 2), default=0.00)
    TotalCredit = Column(Numeric(18, 2), default=0.00)
    Status = Column(String(20), default="Posted")  # 'Posted', 'Draft', 'Reversed'
    CreatedBy = Column(Integer)
    CreatedAt = Column(DateTime, default=datetime.utcnow)


class VoucherEntry(Base):
    __tablename__ = "VoucherEntries"

    VoucherEntryID = Column(Integer, primary_key=True, autoincrement=True)
    VoucherID = Column(Integer, ForeignKey("AccountingVouchers.VoucherID"), nullable=False)
    LedgerAccountID = Column(Integer, ForeignKey("LedgerAccounts.LedgerAccountID"), nullable=False)
    DebitAmount = Column(Numeric(18, 2), default=0.00)
    CreditAmount = Column(Numeric(18, 2), default=0.00)
    Narration = Column(String(255))
