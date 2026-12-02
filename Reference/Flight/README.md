# Flight reference and asset provenance

`original.html` is the exact user-provided `擬真飛行模擬器.html`, retained as the
behavioral and visual specification. SHA-256:

`6B073B5B3FBBB9CA0E8BA5F999BB8B6E754363E383F1F43439D1DBAFF46FEFDD`

The native port does not load this document at runtime. Its `FS` and `AP` closures
are executed only by `Tools/check-flight-reference.mjs` to obtain independent
expected results for the C# tests. That tool uses the repository's existing Three.js
math module; the original document itself is not patched.

Noto Sans CJK TC Regular was downloaded from the official Noto project:
https://github.com/notofonts/noto-cjk/tree/main/Sans/OTF/TraditionalChinese

Font SHA-256:
`DCE08BD4FD91AA8AA76ED8FEA4B694C2DFB8550F67871E326843212DDBEB88B4`

The unmodified font and SIL OFL 1.1 license are distributed together under
`Assets/_Project/Demos/Flight/Resources/`. The source font's embedded copyright and
name records are preserved.
