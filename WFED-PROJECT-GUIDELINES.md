# WFED / RDC_API project guidelines

**Audience:** iSpace engineers building software for **Public Storage** that relates to **Wells Fargo Electronic Deposit (WFED)**.

**Authoritative specification:** `Public Storage/WFED Reference Guide and File Spec Document.pdf` (© 2026 Wells Fargo Bank, N.A. — *Wells Fargo Electronic Deposit service Reference Guide and File Specifications*). If anything here disagrees with the PDF, **the PDF wins**.

---

## 1. Product context

- WFED is a remote-deposit style flow: **X9.37-based** electronic deposit files with **MICR** and **check images**, adapted by Wells Fargo (not identical to raw ANSI X9.37).
- Implementation typically covers **file construction**, **validation**, **transmission** (e.g. SAFE, Connect:Direct — outside this API or via integrations), and **confirmation** handling (Appendix C).
- **eDC** (Electronic Deposit Center) and **exception** handling described in the PDF are operational realities; software should support **traceability** (e.g. **ISN**), **re-transmission**, and **audit-friendly** logging.

---

## 2. How we build the API (incremental)

1. **Map features to PDF sections** (e.g. “File header type 01”, “Check detail type 25”, “Appendix B TIFF”).
2. **Define domain types** (records, enums for record types, strongly typed money where possible) before writing raw byte layout.
3. **Implement validators** that enforce PDF rules (lengths, charset, totals, bundle/cash-letter limits) with **automated tests** using golden vectors from the spec examples.
4. **Expose HTTP endpoints** only where an operational need exists; keep **WFED binary layout** in Application/Infrastructure, not in controllers.
5. **Update Postman** (`RDC_API/Postman/`) for each new endpoint: one folder per **controller**, one request + tests per action.

---

## 3. Non-negotiable format rules (summary)

| Topic | Rule |
|--------|------|
| Annex F | **No** four-byte variable-length prefix from X9.37 Annex F in WFED proprietary format. |
| Record length | **80 bytes** fixed for all record types **except** type **52** (variable sections + binary image). |
| Deposit methods | **Do not** combine **large** and **small** deposit bundle methods in one file. |
| Type 61 / 25 | Type **61** credit must **precede** its related type **25** checks; credit and check **dollar totals** must **balance** per cash letter/file. |
| Images per check | **Front** image **before** **rear**; type **50** + **52** pairs; TIFF **Group 4**, **bi-tonal**, DPI **200 or 240**. |
| ISN | Unique per **banking day** on type **61** and **25**; follow PDF for vendor ID length / truncation. |
| MICR | **WYSIWYG** transcription rules; EPC position **44** only **space** or **4**; on-us max **19** characters in file; **no `*`** in MICR fields for WFED. |
| Type 68 | Optional; **80** char records; max discretionary data rules and **I**/**D**/**C** format codes per PDF. |

---

## 4. Layering (RDC_API solution)

- **RDC_API.Api:** HTTP, DI composition, middleware — **no** WFED byte packing in controllers.
- **RDC_API.Application:** Services, DTOs, validation orchestration, use cases (“build deposit file”, “validate bundle”).
- **RDC_API.Infrastructure:** Repositories, file IO, external clients, low-level **record builders/parsers**.

Reuse team **CODE_STANDARDS** (file-scoped namespaces, DI interfaces, Serilog templates, async + `CancellationToken`, etc.) for all C# code.

---

## 5. Security and compliance

- Treat check images, MICR data, and account identifiers as **highly sensitive**; avoid logging PII/payment data. Follow iSpace / Public Storage security policies and Wells Fargo handling requirements.
- Retention and destruction of **original paper** checks are **business/legal** processes; software should support policies (tracking, cutoffs) but does not replace compliance sign-off.

---

## 6. When the PDF is insufficient

- **Customer-specific** values (ECE numbers, cash letter ID patterns, test vs production indicators) often come from **implementation** with Wells Fargo — model them as **configuration** (Options pattern), not magic strings in code.
- **FRB format** vs **Wells Fargo proprietary** differ (e.g. multiple DDA, discretionary data); branch logic explicitly and document which mode Public Storage uses.

---

## 7. Cursor rules

Workspace rules in `.cursor/rules/` summarize this for the AI agent (`ispace-wfed-domain.mdc`, `rdc-api-wfed-implementation.mdc`). Keep them updated when the PDF or integration decisions change.
