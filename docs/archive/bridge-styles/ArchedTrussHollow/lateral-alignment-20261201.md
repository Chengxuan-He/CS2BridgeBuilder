# Shared lateral alignment with the double-deck arch

The fixed source opening remains 18 m. The construction width reference is now
16.7825927734375 m; it is a mapping reference, not a new source measurement.
The native Hollow side-member centre is 9.25 m. The inspected Pitt end columns
and twenty hangers share centre 8.576904296875 m at road reference
15.4364013671875 m. Equating their target-width centre formulas yields the new
reference, adding 0.60870361328125 m outward displacement per side.

The existing signed side-member coefficients preserve section thickness. Existing
cross-span coefficients extend the transverse connectors to those side interfaces.
No source origins, topology, attribute provenance, width differentials or vertical
frames change. Parameter entries after the road reference retain their original
bytes, including source structure bounds: adding the offset there again would
double-count the correction. The Double lower assembly derives from this same
Hollow input and must be regenerated after this reference update.

Evidence is retained under `artifacts/truss-layer-alignment-20261201/hollow`.
`alignment.json` covers three LODs at six target widths, checks the original
numeric arrays byte-for-byte, and verifies identical calculated side centres.
`check.json` records the native-source topology and frame checks at five widths.
These are offline numerical checks, not placed-game connection, visual or traffic
acceptance. Existing saved bridge assets were not rewritten.
