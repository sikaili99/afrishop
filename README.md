# Afrishop

Afrishop is an open-source store platform for African creators. A creator opens a page, adds what they sell and
gets paid by mobile money or card, in the currency they price in.

Afrishop is a modified version of [GrandNode 2](https://github.com/grandnode/grandnode2), the open-source
e-commerce platform for ASP.NET Core and MongoDB. See [NOTICE](NOTICE) for what was changed and [License](#license)
for the terms.

## What creators can do

- **Sell digital files** such as e-books, templates, music and presets. Buyers download them once their payment is
  confirmed, from the thank-you page and from their order.
- **Sell access with a link or message** such as coaching calls, private communities or files hosted elsewhere.
  Buyers see what the creator wrote, with working links, once they have paid.
- **Price in their own currency.** A creator can price in kwacha, dollars or any currency the store offers. Buyers
  pay that price and see an estimate in their local currency next to it.
- **Run their shop from a creator dashboard** with earnings per currency, recent sales and top products.

Physical goods with shipping, courses, tickets, bookings and memberships are planned.

## Payments

What a buyer can pay with depends on the country they pay from, which they can change at checkout.

| Gateway | Where | Methods |
| --- | --- | --- |
| [Lenco](https://lenco.co) | Zambia | MTN Mobile Money, Airtel Money, cards |
| Stripe Checkout | Elsewhere | Cards |

Gateways are plugins on a shared payments layer (`src/Web/Afrishop.Payments`), so more can be added. Each store
enters its own gateway keys in the admin panel.

## Technology

| Area | Technology |
| --- | --- |
| Backend | ASP.NET Core 10, C# |
| Database | MongoDB 4.0+ |
| Storefront | Vue 3 and Bootstrap 5, with the Afrishop theme (`src/Plugins/Theme.Afrishop`) |
| Panels | Admin, store owner and creator (vendor) panels |
| Extensibility | Plugins for payments, shipping, tax and widgets, plus themes and modules |

## Running it

You need the [.NET SDK](https://dotnet.microsoft.com/download) 10.0.301 or a later 10.0.3xx and
[MongoDB](https://www.mongodb.com/try/download/community) 4.0+.

```bash
git clone https://github.com/sikaili99/afrishop.git
cd afrishop
dotnet build GrandNode.slnx
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Web/Grand.Web
```

Build the whole solution before the first run, because plugins and themes copy themselves into the web project's
output when they are built. On first start the installer asks for the MongoDB connection string and the
administrator account.

To run it in Docker, build the image from the repository's `Dockerfile`:

```bash
docker build -t afrishop .
```

Hosting, scaling and development guides inherited from GrandNode are in [docs](docs), for example
[docs/installation.md](docs/installation.md) and [docs/development.md](docs/development.md).

## Contributing

Issues and pull requests are welcome on [GitHub](https://github.com/sikaili99/afrishop). The project's coding rules
are in [AGENTS.md](AGENTS.md).

## License

Afrishop is free software: you can redistribute it and/or modify it under the terms of the
[GNU General Public License version 3](LICENSE).

Afrishop is built on GrandNode 2, copyright © GrandNode and its contributors, also licensed under GPL-3.0.
GrandNode is a trademark of its owners. Afrishop is an independent project, not affiliated with or endorsed by
GrandNode.

The bundled Inter font is licensed under the SIL Open Font License 1.1
([OFL-Inter.txt](src/Plugins/Theme.Afrishop/Content/fonts/OFL-Inter.txt)).
