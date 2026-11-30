import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [react()],
  resolve: {
    // The app source lives in ../../Frontend; this makes it share the React copy installed here.
    dedupe: ['react', 'react-dom', 'react-router'],
  },
  server: { fs: { allow: ['../..'] } },
  test: {
    environment: 'jsdom',
    setupFiles: ['./setup.ts'],
    include: ['tests/**/*.test.tsx'],
  },
})
