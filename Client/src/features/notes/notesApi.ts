// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { useQuery } from '@tanstack/react-query'
import { ApiError, useApi } from '../../api/client'

/** The model of the app, as in its guideline and ontology under _docker/gaeco/ and Server/Api/Notes/Model.cs. */
export const NOTE = 'https://example.org/gaeco/boilerplate#Note'
export const TITLE = 'https://example.org/gaeco/boilerplate#title'
export const TEXT = 'https://example.org/gaeco/boilerplate#text'
export const IS_ABOUT = 'https://example.org/gaeco/boilerplate#isAbout'

/** A note; `version` is what an edit sends as `basedOn`. A value the user may not read is null. */
export type Note = {
	nodeId: string
	version: number
	title: string | null
	text: string | null
	author: string | null
	/** ISO 8601. */
	created: string | null
}
/** A reply, the app's own data; `mine` if the user wrote it and may edit or delete it. */
export type Reply = { id: string; author: string | null; text: string; created: string; edited: string | null; mine: boolean }
/** A node at the other end of a relation; `name` only if one is readable. */
export type NodeRef = { nodeId: string; classification: string; name: string | null }
/** The note, the node it is about, the replies, the oldest first. */
export type Thread = { note: Note; about: NodeRef | null; replies: Reply[] }
export type ThreadSummary = { note: Note; about: NodeRef | null; replies: number; lastActivity: string }
export type NodeNotes = { node: NodeRef; threads: Thread[] }
/** The properties of a note the user may read and write in the use case. */
export type NoteRights = { readable: string[]; writable: string[] }

// Everything under NOTES_KEY is refetched once the server read the graph further (ConsumptionProgress).
export const NOTES_KEY = 'notes'
export const RIGHTS_KEY = 'rights'

/** The last part of an IRI, for showing a classification or predicate without its namespace. */
export const localName = (iri: string) => iri.slice(Math.max(iri.lastIndexOf('#'), iri.lastIndexOf('/')) + 1)

/** A node as the UI names it: its name, else its classification. */
export const nodeLabel = (node: NodeRef) => node.name || localName(node.classification)

export const useNoteRights = (useCaseId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [RIGHTS_KEY, useCaseId],
		queryFn: () => call<NoteRights>(`/api/use-cases/${useCaseId}/notes/rights`),
		enabled: ready && !!useCaseId,
	})
}

/** Every thread of the use case, the last active first. */
export const useThreads = (useCaseId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [NOTES_KEY, useCaseId, 'threads'],
		queryFn: () => call<ThreadSummary[]>(`/api/use-cases/${useCaseId}/notes`),
		enabled: ready && !!useCaseId,
	})
}

/** The thread of a note: the note from the graph, its replies from the app's database; null if the use case has no such note. */
export const useThread = (useCaseId: string | undefined, nodeId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [NOTES_KEY, useCaseId, 'thread', nodeId],
		queryFn: () =>
			call<Thread>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId!)}`).catch(error => {
				if (error instanceof ApiError && error.status === 404) return null
				throw error
			}),
		enabled: ready && !!useCaseId && !!nodeId,
	})
}

/** The threads on a node of any classification, or null if the use case has no such node. */
export const useNodeNotes = (useCaseId: string | undefined, nodeId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [NOTES_KEY, useCaseId, 'node', nodeId],
		queryFn: () =>
			call<NodeNotes>(`/api/use-cases/${useCaseId}/nodes/${encodeURIComponent(nodeId!)}/notes`).catch(error => {
				if (error instanceof ApiError && error.status === 404) return null
				throw error
			}),
		enabled: ready && !!useCaseId && !!nodeId,
	})
}
