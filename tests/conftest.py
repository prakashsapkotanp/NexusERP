import pytest
from sqlalchemy import create_engine
from sqlalchemy.orm import sessionmaker
from src.db.database import Base
from src.db.models import Tenant, FiscalYear, MST_TaxationType, MST_TaxationGroup, MST_TaxationSubGroup
from datetime import date as datetime_date

@pytest.fixture(name="db")
def db_fixture():
    engine = create_engine("sqlite:///:memory:", connect_args={"check_same_thread": False})
    Base.metadata.create_all(bind=engine)
    Session = sessionmaker(bind=engine)
    session = Session()

    # Seed basic default tenant, fiscal year, and taxes
    tenant = Tenant(TenantName="Test Tenant", CalendarPreference="AD")
    session.add(tenant)
    session.flush()

    tax_type = MST_TaxationType(TaxationCode="VAT", TaxationTypeName="Value Added Tax")
    session.add(tax_type)
    session.flush()

    tax_group = MST_TaxationGroup(
        TaxationTypeId=tax_type.TaxationTypeId,
        TaxationGroupCode="STD",
        TaxationGroupName="Standard Rate"
    )
    session.add(tax_group)
    session.flush()

    sub_group = MST_TaxationSubGroup(
        TaxationGroupId=tax_group.TaxationGroupId,
        TaxationSubGroupCode="VAT13",
        TaxationSubGroupName="13% Standard VAT",
        TaxationRate=13.00,
        IsTaxExempt=False
    )
    session.add(sub_group)
    session.flush()

    fy = FiscalYear(
        TenantID=tenant.TenantID,
        FiscalYearCode="FY2025/26",
        CalendarType="AD",
        StartDate=datetime_date(2025, 1, 1),
        EndDate=datetime_date(2025, 12, 31),
        IsActive=True
    )
    session.add(fy)
    session.flush()

    session.commit()
    yield session
    session.close()
