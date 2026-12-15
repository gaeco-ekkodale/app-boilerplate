// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { useMutation, useQuery } from '@tanstack/react-query'
import { useApi } from '../../../api/client'
import { NOTES_KEY } from '../notesApi'

/** What a write sent; `skipped` lists the properties left out because the user may not write them. */
export type WriteAccepted = { nodeId: string; changeId: string; skipped: string[] }

/** Where the samples of a use case are. */
export type SampleStatus = {
	state: 'none' | 'waiting-for-rights' | 'sending' | 'sent'
	notWritable: string[]
	batchId: string | null
	applied: boolean
}

// Writes go into the app's inbox; they show once the router applied them and the server read them
// back, which the progress snackbar reports and then refetches.

export const useSaveNote = (useCaseId: string | undefined) => {
	const { call } = useApi()
	return useMutation({
		mutationFn: ({ nodeId, ...note }: { nodeId?: string; title?: string; text?: string; basedOn?: number }) =>
			nodeId
				? call<WriteAccepted>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId)}`, { method: 'PUT', body: JSON.stringify(note) })
				: call<WriteAccepted>(`/api/use-cases/${useCaseId}/notes`, { method: 'POST', body: JSON.stringify(note) }),
	})
}

/** Withdraws the app's statement of the note; it stays while another source knows it. */
export const useWithdrawNote = (useCaseId: string | undefined) => {
	const { call } = useApi()
	return useMutation({
		mutationFn: (nodeId: string) => call<WriteAccepted>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId)}`, { method: 'DELETE' }),
	})
}

export const useLink = (useCaseId: string | undefined, nodeId: string | undefined) => {
	const { call } = useApi()
	return useMutation({
		mutationFn: ({ object, remove }: { object: string; remove?: boolean }) =>
			remove
				? call<WriteAccepted>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId!)}/links/${encodeURIComponent(object)}`, { method: 'DELETE' })
				: call<WriteAccepted>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId!)}/links`, { method: 'POST', body: JSON.stringify({ object }) }),
	})
}

export const useSampleStatus = (useCaseId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		// Under the notes, so that the progress snackbar refetches it with them.
		queryKey: [NOTES_KEY, useCaseId, 'samples'],
		queryFn: () => call<SampleStatus>(`/api/use-cases/${useCaseId}/samples`),
		enabled: ready && !!useCaseId,
	})
}

/** Asks for the samples, or withdraws them with an empty snapshot batch. */
export const useSamples = (useCaseId: string | undefined) => {
	const { call } = useApi()
	return useMutation({
		mutationFn: (remove: boolean) => call(`/api/use-cases/${useCaseId}/samples`, { method: remove ? 'DELETE' : 'POST' }),
	})
}
