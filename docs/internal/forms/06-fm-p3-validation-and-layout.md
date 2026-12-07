# 06 — Forms: layout grid and responsive flow

> Part of the [forms design](README.md). The uniform layout grid that replaced the first unit flow (asked by the user
> during FM-P3); how fields fill rows, how sections sit on the grid, phone widths.

## 1. Layout: what was wrong and what the web does

The user marked holes in the gallery forms (Zip → Street, Number → City, after State, between Tiny/Small fields). Causes in
the FM-P1 flow:

1. **"A field never straddles a column"**: a field that did not fit the rest of a column jumped to the next column, leaving a hole.
2. **Rows never filled**: what a row left at its end stayed empty.
3. **Uneven gutters**: inside a column fields were half a gap apart, across columns a full gap.
4. **Sections indented** behind a start border, so their fields did not line up with the fields around them.
5. **One-column width caps on phones**: at phone width fields stopped at their width token (half the screen) with ragged right edges.

How web form layouts handle it (Bootstrap and Ant Design 12/24-column spans, Material 3 layout grid and window size classes,
Carbon 16-column grid; NN/g on single-column forms): one uniform grid, **the same gutter between every track**, fields span N
tracks and may start on any track; designers make rows add up, and flex layouts grow (and shrink) fields to fill a row;
container width picks 1 / 2 / 3 columns (Material 3 compact < 600, medium < 840, expanded); on phones fields are full width;
sections are a heading on the same grid, separated by a divider, not an indented box.

## 2. The new flow (`YFormPanel`, `FormColumns`)

| Rule | Before | Now |
|---|---|---|
| Grid | 6 units per column, half gap inside a column | **6 tracks per column, one uniform gutter** (`ColumnSpacing`) |
| Start | at the next column when a field does not fit the rest of the column | **any track** (fields pack, no holes) |
| Row end | left empty | **`FormColumns.FillRow`**: the row's empty tracks go to its Medium and wider fields equally; a row of only Tiny/Small fields grows each up to one column (a lone date stays a date's width) |
| Large | wraps when 12 tracks do not fit | **shrinks to one column to finish a row** (`MinUnits`), so `Kind | Code | Name` stay together |
| Width caps | every one-column form | only when one column is **forced** on a wide container (`MaxColumns="1"` in a dialog); on narrow screens fields fill the width |
| Columns | most of `MaxColumns` whose 280 px minimum fits, 40 px hysteresis | unchanged (≈ Material 3 breakpoints) |
| Sections | indented, start border | **on the form's grid**, hairline divider above the heading |

Shots: `artifacts/shots/fm-p3` (1440 light/dark, 820 tablet, 460 phone, Save clicked).
