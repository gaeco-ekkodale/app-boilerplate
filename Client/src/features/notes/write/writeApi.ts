// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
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

/** A new thread on a node. */
export const useNewNote = (useCaseId: string | undefined, nodeId: string) => {
	const { call } = useApi()
	return useMutation({
		mutationFn: (note: { title?: string; text: string }) =>
			call<WriteAccepted>(`/api/use-cases/${useCaseId}/nodes/${encodeURIComponent(nodeId)}/notes`, { method: 'POST', body: JSON.stringify(note) }),
	})
}

/**
 * The replies are the app's own data: written to its database at once, not through the graph, so the
 * notes are read again right after.
 */
const useReplyWrite = <T,>(mutationFn: (input: T) => Promise<unknown>) => {
	const queryClient = useQueryClient()
	return useMutation({ mutationFn, onSuccess: () => queryClient.invalidateQueries({ queryKey: [NOTES_KEY] }) })
}

const repliesOf = (useCaseId: string | undefined, noteId: string) =>
	`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(noteId)}/replies`

export const useReply = (useCaseId: string | undefined, noteId: string) => {
	const { call } = useApi()
	return useReplyWrite((text: string) => call(repliesOf(useCaseId, noteId), { method: 'POST', body: JSON.stringify({ text }) }))
}

/** Changes the text of the user's own reply. */
export const useEditReply = (useCaseId: string | undefined, noteId: string) => {
	const { call } = useApi()
	return useReplyWrite(({ id, text }: { id: string; text: string }) =>
		call(`${repliesOf(useCaseId, noteId)}/${id}`, { method: 'PUT', body: JSON.stringify({ text }) }),
	)
}

/** Deletes the user's own reply. */
export const useDeleteReply = (useCaseId: string | undefined, noteId: string) => {
	const { call } = useApi()
	return useReplyWrite((id: string) => call(`${repliesOf(useCaseId, noteId)}/${id}`, { method: 'DELETE' }))
}

/** An edit: only the values that changed, with the version the user saw. */
export const useEditNote = (useCaseId: string | undefined) => {
	const { call } = useApi()
	return useMutation({
		mutationFn: ({ nodeId, ...edit }: { nodeId: string; title?: string; text?: string; basedOn: number }) =>
			call<WriteAccepted>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId)}`, { method: 'PUT', body: JSON.stringify(edit) }),
	})
}

/** Archives the note for everyone and deletes its replies. */
export const useDeleteNote = (useCaseId: string | undefined) => {
	const { call } = useApi()
	return useMutation({
		mutationFn: (nodeId: string) => call<WriteAccepted>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId)}`, { method: 'DELETE' }),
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
