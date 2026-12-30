import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import { viteStaticCopy } from 'vite-plugin-static-copy'

/** Fonts, character maps and image decoders that pdf.js loads only for the books that need them. */
const pdfAssets = ['cmaps', 'iccs', 'standard_fonts', 'wasm'].map((folder) => ({
  src: `node_modules/pdfjs-dist/${folder}/*`,
  dest: `pdfjs/${folder}`,
  rename: { stripBase: true as const },
}))

export default defineConfig({
  plugins: [react(), viteStaticCopy({ targets: pdfAssets })],
  server: {
    port: 5173,
    strictPort: true,
    proxy: { '/api': process.env.LIBER_API ?? 'http://localhost:5210' },
  },
})
