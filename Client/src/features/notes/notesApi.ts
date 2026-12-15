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
export const FOLLOWS = 'https://example.org/gaeco/boilerplate#follows'

/** A note; `version` is what an edit sends as `basedOn`. A value the user may not read is null. */
export type Note = { nodeId: string; version: number; title: string | null; text: string | null }

/** A relation of a note to another node, whoever wrote it. */
export type NoteLink = { predicate: string; outgoing: boolean; nodeId: string; classification: string; title: string | null }

/** The properties of a note the user may read and write in the use case. */
export type NoteRights = { readable: string[]; writable: string[] }

export const NOTES_KEY = 'notes'
export const RIGHTS_KEY = 'rights'

/** The last part of an IRI, for showing a classification or predicate without its namespace. */
export const localName = (iri: string) => iri.slice(Math.max(iri.lastIndexOf('#'), iri.lastIndexOf('/')) + 1)

export const useNoteRights = (useCaseId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [RIGHTS_KEY, useCaseId],
		queryFn: () => call<NoteRights>(`/api/use-cases/${useCaseId}/notes/rights`),
		enabled: ready && !!useCaseId,
	})
}

export const useNotes = (useCaseId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [NOTES_KEY, useCaseId],
		queryFn: () => call<Note[]>(`/api/use-cases/${useCaseId}/notes`),
		enabled: ready && !!useCaseId,
	})
}

/** One note, or null if the use case has none with this id. */
export const useNote = (useCaseId: string | undefined, nodeId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [NOTES_KEY, useCaseId, nodeId],
		queryFn: () =>
			call<Note>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId!)}`).catch(error => {
				if (error instanceof ApiError && error.status === 404) return null
				throw error
			}),
		enabled: ready && !!useCaseId && !!nodeId,
	})
}

/** The links of a note in the graph: written by this app, a user in another app or an importer. */
export const useNoteLinks = (useCaseId: string | undefined, nodeId: string | undefined) => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [NOTES_KEY, useCaseId, nodeId, 'links'],
		queryFn: () => call<NoteLink[]>(`/api/use-cases/${useCaseId}/notes/${encodeURIComponent(nodeId!)}/links`),
		enabled: ready && !!useCaseId && !!nodeId,
	})
}
