# Contributing

1. Open an issue before a large change.
2. Keep the layer rules in [Architecture](docs/en/architecture.md). External libraries belong in an adapter.
3. Add a test. Run `dotnet test Automotive.Net.slnx`, and run the core tests again with `AUTOMOTIVE_NATIVE=0`.
4. A gallery sample is a method between `// <code id>` and `// </code>` in `apps/Automotive.Net.Gallery.Core/Samples`. The tests compile the displayed code and run every sample over its input range.
5. Write user-facing text in English and Indonesian. C# blocks in the guides are compiled by the tests.
6. After an API change run `dotnet run --project tools/Automotive.Net.ApiDocs -- docs/api` and update the changelog.

To change the 3D viewer of the web gallery, edit `apps/Automotive.Net.Gallery.Web/client/viewer.js` and run `npm install` and `npm run build` there.

---

Kontribusi dalam Bahasa Indonesia diterima. Created by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
