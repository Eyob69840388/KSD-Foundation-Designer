# ETABS API compile-shape stub (NOT the CSI API)

This project exists **only** so the `#if KSD_ETABS_API` branch of `src/Ksd.Infrastructure.Etabs` can be
compile-checked on machines without ETABS:

    dotnet build tests/EtabsApiCompileShapeStub -c Release
    dotnet build src/Ksd.Infrastructure.Etabs -c Release -p:EtabsApiDll=$PWD/tests/EtabsApiCompileShapeStub/bin/Release/net48/ETABSv1.dll

It declares exactly the six members tagged `[UNVERIFIED-API]` with the **assumed** shapes. It proves nothing
about the real CSI assembly: names, signatures and semantics remain UNVERIFIED until P0-01-C on the
Windows test PC. It is not part of the solution, is never referenced by production code, and must never be
deployed or copied next to ETABS.
