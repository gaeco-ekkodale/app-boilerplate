// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { QueryClient } from '@tanstack/react-query'
import { useAuth } from 'react-oidc-context'

export class ApiError extends Error {
	constructor(
		readonly status: number,
		message: string,
		/** Whether the server sent a problem document, i.e. refused the request itself. */
		readonly problem = false,
		/** Seconds from `Retry-After`, sent with a 503 while the server still reads what the answer needs. */
		readonly retryAfter?: number,
	) {
		super(message)
	}
}

/**
 * One cache for App and Viewer, so that both show the same data. A 503 is asked again after its
 * `Retry-After`; other refusals of the server are not.
 */
export const queryClient = new QueryClient({
	defaultOptions: {
		queries: {
			retry: (failures, error) => (error instanceof ApiError ? error.status === 503 && failures < 20 : failures < 3),
			retryDelay: (failures, error) =>
				error instanceof ApiError && error.retryAfter ? error.retryAfter * 1000 : Math.min(1000 * 2 ** failures, 30_000),
		},
	},
})

/** The error of a failed call: a problem document (RFC 9457) gives its `detail`. */
const errorOf = async (response: Response) => {
	const retryAfter = Number(response.headers.get('Retry-After')) || undefined
	const text = await response.text()
	if (response.headers.get('Content-Type')?.includes('application/problem+json')) {
		const problem = JSON.parse(text) as { title?: string; detail?: string }
		return new ApiError(response.status, problem.detail || problem.title || response.statusText, true, retryAfter)
	}
	return new ApiError(response.status, text || response.statusText, false, retryAfter)
}

/**
 * Calls the app's own server with the token the PluginHost hands the plugin through
 * react-oidc-context. The token names the client app-<slug> in aud and carries its roles; the
 * PluginHost renews it with the shell session, so read it at each call.
 */
export const useApi = () => {
	const token = useAuth().user?.access_token

	const call = async <T>(path: string, init?: RequestInit): Promise<T> => {
		const response = await fetch(`${import.meta.env.VITE_API_URL}${path}`, {
			...init,
			headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}`, ...init?.headers },
		})
		if (!response.ok) throw await errorOf(response)
		return (response.status === 204 ? undefined : await response.json()) as T
	}

	return { call, ready: !!token }
}
