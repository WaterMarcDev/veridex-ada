import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';
import { resolve } from 'path';

export default defineConfig({
  plugins: [vue()],
  define: {
    'process.env.NODE_ENV': JSON.stringify('production'),
    'process.env': JSON.stringify({ NODE_ENV: 'production' }),
    'global': 'window'
  },
  resolve: {
    alias: {
      '@': resolve(__dirname, './src')
    }
  },
  build: {
    outDir: 'dist/widget',
    lib: {
      entry: resolve(__dirname, 'src/widget/entry.ts'),
      name: 'VeridexAdaWidget',
      fileName: 'veridex-ada',
      formats: ['iife']
    },
    rollupOptions: {
      output: {
        assetFileNames: '[name][extname]',
        entryFileNames: 'veridex-ada.js'
      }
    },
    emptyOutDir: false
  }
});
