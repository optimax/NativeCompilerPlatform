# Three-Layer Type Model v1 — Draft

**Status:** Approved (2026-11-17, the user's answer (c) to TO-DO "Documents: The Type Model Draft's Status"). Implements NC-010.3 ([decision record](../decisions/NC-010-multilanguage-architecture.md)); milestone M2A (Plan §13). Companion to the [frontend contract draft](frontend-contract-v1-draft.md). Its tables of the runtime kinds and of Native C#'s types are the [object ABI](object-abi-v1-draft.md)'s, in its section 3, so that a layout has one place; section 2 follows the user's answer (a) of 2026-11-16 to TO-DO "Platform: The Three Type Layers Across Languages".

Every type at the platform boundary has three identities (Plan §8A.2), and they must not be confused: two source types are not interchangeable because their layouts match, and a type's ABI can change (each change a new version of the object ABI until it is frozen, as its status says) without its source or runtime meaning changing.

| Layer | Owned by | Decides |
|---|---|---|
| **Source-language type** | the frontend | identity, overload resolution, visibility, implicit conversions, generic rules |
| **Canonical runtime type** | the shared runtime | storage and ownership: object header, reference counting, destruction, dispatch, type tests |
| **ABI type** | the backend, per target | size, alignment, calling convention, symbol names, cross-module compatibility |

## 1. The kinds and their layouts

The canonical runtime kinds (a primitive, an inline struct, a native class, a counted string, array, box or delegate, an `object` slot, an interface reference), their layouts on Windows x64, and the kind and ownership of each Native C# type are the object ABI's section 3 ("The objects" and "Native C#'s types"); calls are its section 7.

## 2. Crossing languages

A Native Pascal type and a Native C# type may share a canonical runtime kind without being the same source type. Crossing between them needs a declared conversion or an ABI adapter (Plan §8A.2, §8A.5). The user confirmed on 2026-11-16 how that is declared (NC-010.3, "How a crossing is declared"): each type that crosses keeps its identity in the `.nlib`'s neutral declarations, which are the declared mapping (a Pascal enumeration declared as an enumeration with its values, an array of it as an array of that enumeration, `ByteBool`, `WordBool` and `LongBool` as types of their own); where the runtime type is shared and the semantics agree, the value passes as it is, with no conversion at run time; a conversion function is declared only where the two languages' semantics differ. The initial cross-language subset is scalars, explicitly laid-out POD records, opaque handles, versioned native object pointers, and designated UTF-16 string adapters; Native Pascal's `string` is the RC string itself (its lowering on the `pascal-frontend` branch, 2026-11-05): Pascal and C# strings are one type across languages, a Pascal write never changing a string another holder sees (copy-on-write), and Pascal's `nil`, its empty string, shown to C# as a possibly null `string?` (`Documents/architecture/nlib-v1-draft.md`, section 4, by the user's requirement of 2026-11-06 that Pascal and C# `.nlib`s be compatible). Pascal sets, variant records and byte strings need their own decisions.

## 3. Open points

- Plan §16, item 18: the cross-language mappings beyond those the libraries' declarations make so far (section 2). Item 17, the Pascal dialect, is decided (Delphi 13), and item 2, the descriptor ABI, is the object ABI.
- Plan §16, item 7, delegate closure ownership, and the object ABI's freeze are the object ABI's own open points.
