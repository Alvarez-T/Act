# Primitive values — generated single-value types for the whole ecosystem — Questions

## VO-Q1 · 2026-12-09 · ⚑VO9

Kind: observation
Asked: but what if INewId could be another type rather than Guid? like the Cest code? … like SKU then this will work well?
Question: Should INewId<X> be limited to Guid-backed types, or serve ids of other backing types too?
Answer: INewId stays for ids that need only the clock: the generator writes New for Guid (version 7); other backing types may list it and write New themselves (a Snowflake long). Cest is assigned by the tax tables and never created; a SKU needs a database sequence or product data, so it keeps its own factory
Turned on: Cest and SKU were wrong examples: not minted from the clock; the real non-Guid case is a time-based Snowflake id
Outcome: ⚑VO9 changed
Tags: scope
