import tailwindcss from '@tailwindcss/vite';
import { fileURLToPath, URL } from 'node:url';
import { defineConfig } from 'vitest/config';
import plugin from '@vitejs/plugin-react';

// https://vitejs.dev/config/
export default defineConfig({
    plugins: [tailwindcss(), plugin()],
    resolve: {
        alias: {
            '@': fileURLToPath(new URL('./src', import.meta.url)),
        },
    },
    server: {
        port: 60703,
    },
    test: {
        globals: true,
        environment: 'jsdom',
        setupFiles: './src/vitest-setup.ts',
        coverage: {
            exclude: ['src/components/ui/**'], // exclude shadcn/ui components from coverage report
        },
    }
});
