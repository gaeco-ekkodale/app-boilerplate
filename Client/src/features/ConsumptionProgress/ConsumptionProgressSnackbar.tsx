// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { type QueryKey, useQueryClient } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { USE_CASES_KEY } from '../../api/useCases'
import { NOTES_KEY, RIGHTS_KEY } from '../notes/notesApi'
import ProgressSnackbar from '../progress/ProgressSnackbar'
import type { ProgressActivity } from '../progress/progressBoard'
import { type ConsumptionProgress, useConsumptionProgress } from './useConsumptionProgress'

type Source = {
	/** What is being done. */
	busy: string
	/** Shown for a while once it is through. */
	done: string
	/** Queries showing what the stream brings, refetched once it is through. */
	refetch: QueryKey[]
}

/** The streams of the server's progress hub, in the order of the snackbar. */
const SOURCES: Record<string, Source> = {
	useCases: { busy: 'Reading use cases', done: 'Use cases read', refetch: [[USE_CASES_KEY]] },
	// A use case assigned or withdrawn shows on the graph stream.
	graph: { busy: 'Reading notes', done: 'Notes read', refetch: [[NOTES_KEY], [USE_CASES_KEY]] },
	// Rights decide what the notes show and what may be written.
	rights: { busy: 'Reading access rights', done: 'Access rights read', refetch: [[RIGHTS_KEY], [NOTES_KEY]] },
}

const ORDER = Object.keys(SOURCES)

const isBusy = (progress: ConsumptionProgress) => progress.pending > 0 || progress.rereading || progress.retrying

const activityOf = (progress: ConsumptionProgress, source: Source): ProgressActivity => ({
	id: progress.source,
	kind: 'consume',
	title: progress.rereading ? `${source.busy} again from the start` : source.busy,
	doneTitle: source.done,
	error: progress.retrying,
	// The bar counts from where this catch-up began.
	left: progress.pending,
	position: progress.applied,
})

/**
 * Shows in a snackbar what the server reads, from its own progress hub. Once a stream is through,
 * the queries showing it are refetched, so that a written note appears without a reload.
 */
const ConsumptionProgressSnackbar = () => {
	const queryClient = useQueryClient()
	const [activities, setActivities] = useState<ProgressActivity[]>([])
	const seen = useRef(new Map<string, ConsumptionProgress>())

	useConsumptionProgress(`${import.meta.env.VITE_API_URL}/hubs/progress`, streams => {
		const next: ProgressActivity[] = []
		for (const progress of [...streams].sort((a, b) => ORDER.indexOf(a.source) - ORDER.indexOf(b.source))) {
			const source = SOURCES[progress.source]
			if (!source) continue
			const previous = seen.current.get(progress.source)
			seen.current.set(progress.source, progress)

			if (isBusy(progress)) {
				next.push(activityOf(progress, source))
				continue
			}

			// Through. A small change between two messages shows only in a moved position.
			if (previous && (isBusy(previous) || previous.applied !== progress.applied))
				for (const queryKey of source.refetch) void queryClient.invalidateQueries({ queryKey })
		}

		setActivities(next)
	})

	return <ProgressSnackbar activities={activities} locale='en-US' />
}

export default ConsumptionProgressSnackbar
