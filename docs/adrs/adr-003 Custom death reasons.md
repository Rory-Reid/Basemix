# Custom death reasons

## Status

Accepted

## Context

Users want to customise the list of causes of death available when marking a rat as deceased. Basemix ships with a seeded list of built-in reasons, adopted with permission from another popular rat breeding system. Users should be able to trim that list down to what they use or add their own reasons.

At the same time, death reasons are useful data beyond a single installation. In future Basemix could support exporting/importing rats between instances, or a compatible service or app that offers enhanced features across users. Comparing or merging data across instances requires some notion of shared identity for a death reason, without creating clashes as more built-ins are provisioned over time.

Exports, imports and any web service do not exist today. We do not want to design speculative infrastructure for them now, particularly if it constrains the day-to-day user experience.

## Decision

Death reasons remain a lookup table in the local SQLite database, with local IDs used only within that database. Each reason additionally has:

- A stable, immutable `code`, used for future cross-instance identity.
- A user-editable display `reason` (label).
- An `is_builtin` flag.
- A `hidden` flag.

Built-in reasons have deterministic, human-readable codes in the `basemix:builtin:` namespace. Their code and label are immutable. Users can hide and restore built-ins but cannot rename or delete them, so a built-in code can never silently come to mean a different cause of death. Built-ins can be added in future releases without clashing with existing codes or user data.

Custom reasons are created with a unique code in the `local:` namespace (`local:<uuid>` using a canonical hyphenated UUIDv7). Their display label can be renamed freely because the code carries no external semantic meaning. Unused custom reasons can be deleted; custom reasons used by a rat cannot be deleted and should be hidden instead. Hidden reasons remain stored and continue to display correctly on rats already assigned to them.

A dedicated death reasons management page lives under Settings at `/settings/death-reasons`, linked from the Settings page. It is not a top-level navigation item. Changes on this page save immediately, in keeping with the existing save-as-you-go approach for related data. Users can add custom reasons, rename or delete custom reasons, hide or restore any reason, and reveal hidden reasons.

No import, export or mapping behaviour is implemented as part of this decision.

## Deferred: mapping for cross-instance correlation

A future sidecar mapping table (for example, mapping local reason IDs/codes to canonical codes in one or more external schemes) can be added without touching rat records or the death reasons table. When exports/imports or a web service exist, they should carry the reason code and label rather than local IDs, and imports should resolve codes or create local reasons preserving incoming codes where appropriate.

Keeping this mapping out of the first implementation is deliberate: its scheme names, provenance and any canonical registry are easier to design when there is a concrete consumer. Nothing in the day-one design prevents adding it later.

## Consequences

- Users can customise their death reasons with both a simple shortlist and custom additions.
- Built-in reasons are trustworthy identifiers across installations and future versions; they can be hidden without losing their links to existing rats.
- Custom reasons are editable and deletable where safe, with used custom reasons retained via hiding.
- Existing rat death reason references continue to work unchanged because local IDs are preserved.
- Future exports, imports or services already have stable codes to work with for built-in reasons and unique local codes for user-defined reasons.
- Cross-instance mapping and unification of custom reasons remain unsolved until a future mapping feature is deliberately designed.
