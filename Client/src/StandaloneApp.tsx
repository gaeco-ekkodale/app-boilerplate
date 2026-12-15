// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { UserManager, WebStorageStateStore } from 'oidc-client-ts'
import { useEffect, useState } from 'react'
import { AuthProvider, useAuth } from 'react-oidc-context'
import { BrowserRouter } from 'react-router-dom'
import App from './App'
import type { FileRef, PluginProps, Selection } from './plugin/props'
import Viewer from './Viewer'

/**
 * `npm run dev` only, never federated: logs in with a public client of your own and plays the
 * PluginHost, with the App on the left and the Viewer in a bar on the right.
 */
const userManager = new UserManager({
	authority: import.meta.env.VITE_KEYCLOAK_AUTHORITY,
	client_id: import.meta.env.VITE_KEYCLOAK_CLIENT_ID,
	scope: 'openid profile email',
	redirect_uri: `${window.location.origin}/`,
	post_logout_redirect_uri: `${window.location.origin}/`,
	userStore: new WebStorageStateStore({ store: window.sessionStorage }),
})

const FileViewer = ({ file }: { file: FileRef }) => (
	<a className='text-primary underline' href={file.url} target='_blank' rel='noreferrer'>
		{file.title ?? file.url}
	</a>
)

const Host = () => {
	const auth = useAuth()
	const [selection, setSelection] = useState<Selection | null>(null)

	useEffect(() => {
		if (!auth.isAuthenticated && !auth.isLoading && !auth.activeNavigator && !auth.error) void auth.signinRedirect()
	}, [auth])

	if (auth.error) return <p className='p-6 text-red-700'>Login failed: {auth.error.message}</p>
	if (!auth.isAuthenticated) return <p className='p-6 text-gray-600'>Logging in…</p>

	const props: PluginProps = { selection, select: next => setSelection(next), FileViewer }

	return (
		<div className='flex h-screen'>
			<main className='min-w-0 flex-1'>
				<App {...props} />
			</main>
			{selection && (
				<aside className='w-96 border-l border-gray-200'>
					<Viewer {...props} />
				</aside>
			)}
		</div>
	)
}

const StandaloneApp = () => (
	<BrowserRouter>
		<AuthProvider
			userManager={userManager}
			onSigninCallback={() => window.history.replaceState({}, document.title, window.location.pathname)}
		>
			<Host />
		</AuthProvider>
	</BrowserRouter>
)

export default StandaloneApp
