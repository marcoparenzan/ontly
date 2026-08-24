from __future__ import annotations

import asyncio
from uuid import uuid4

from generated.sales import (
    CreateCustomer,
    Customer,
    CustomerId,
    CustomerName,
    CustomerService,
    OrderCount,
)


class InMemoryCustomerService:
    async def create(self, input: CreateCustomer) -> Customer:
        return Customer(
            id=CustomerId(uuid4()),
            name=input.name,
            order_count=OrderCount(0),
        )


async def main() -> None:
    service: CustomerService = InMemoryCustomerService()
    request = CreateCustomer(name=CustomerName("Ada Lovelace"))
    customer = await service.create(request)

    print(f"Created customer {customer.name.value}")
    print(f"Customer ID: {customer.id.value}")
    print(f"Orders: {customer.order_count.value}")


if __name__ == "__main__":
    asyncio.run(main())
