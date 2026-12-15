// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { federation } from '@module-federation/vite'
import { ENV_KEYS } from './env.d'

export default defineConfig(({ mode }) => {
	// In production the values are placeholders, which docker/docker-entrypoint.sh replaces at
	// container start; in development Vite reads .env.
	const define: Record<string, string> = {}

	if (mode === 'production')
		ENV_KEYS.forEach(key => {
			define[`import.meta.env.${key}`] = JSON.stringify(`${key}_PLACEHOLDER`)
		})

	return {
		define,
		plugins: [
			react(),
			tailwindcss(),
			federation({
				name: 'boilerplate',
				// The label app.mfe.entrypointPath of both containers.
				filename: 'assets/remoteEntry.js',
				// The label app.mfe.exposedModule: App in the menu, Viewer in the viewer bar.
				exposes: {
					'./App': './src/App.tsx',
					'./Viewer': './src/Viewer.tsx',
				},
				// Must match the PluginHost: one React tree, one router, one auth context.
				shared: {
					react: { singleton: true },
					'react-dom': { singleton: true },
					'react-router-dom': { singleton: true },
					'react-oidc-context': { singleton: true },
				},
				dts: false,
			}),
		],
		build: {
			target: 'esnext',
			rolldownOptions: {
				// Minified without the compress pass, which would rewrite the placeholders.
				output: { minify: { compress: false, mangle: true, codegen: true } },
			},
		},
		server: {
			host: 'localhost',
			port: 5384,
			headers: { 'Access-Control-Allow-Origin': '*' },
		},
	}
})
