// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import type { ViewerProps } from '../../plugin/props'
import { localName, NOTE, nodeLabel, useNodeNotes, useThread } from './notesApi'
import ThreadView from './ThreadView'
import { NoteComposer } from './write'

type Props = Pick<ViewerProps, 'selection' | 'select'>

/**
 * The viewer in the PluginHost's viewer bar, for a selected node of any classification (label
 * app.mfe.viewer.classifications "*"): the threads written on it and a new note. For a selected note
 * it shows its thread. Plain, without a header of its own.
 */
const NoteViewer = ({ selection, select }: Props) => {
	const current = selection ?? null
	const message = !current ? 'Select a node.' : !current.useCaseId ? 'The selection names no use case.' : undefined
	return (
		<div className='h-full w-full overflow-auto bg-light p-4'>
			{message || !current?.useCaseId ? (
				<p className='text-sm text-gray-600'>{message}</p>
			) : current.classification === NOTE ? (
				<NoteThread useCaseId={current.useCaseId} nodeId={current.nodeId} select={select} />
			) : (
				<NodeNotesView useCaseId={current.useCaseId} nodeId={current.nodeId} />
			)}
		</div>
	)
}

type ViewProps = { useCaseId: string; nodeId: string }

const NoteThread = ({ useCaseId, nodeId, select }: ViewProps & Pick<ViewerProps, 'select'>) => {
	const thread = useThread(useCaseId, nodeId)
	if (thread.isPending) return <p className='text-sm text-gray-600'>Loading…</p>
	if (thread.isError) return <p className='text-sm text-red-700'>The note could not be loaded: {thread.error.message}</p>
	if (!thread.data) return <p className='text-sm text-gray-600'>This note is not in the use case.</p>
	return <ThreadView useCaseId={useCaseId} thread={thread.data} select={select} showAbout />
}

const NodeNotesView = ({ useCaseId, nodeId }: ViewProps) => {
	const notes = useNodeNotes(useCaseId, nodeId)
	if (notes.isPending) return <p className='text-sm text-gray-600'>Loading…</p>
	if (notes.isError) return <p className='text-sm text-red-700'>The notes could not be loaded: {notes.error.message}</p>
	if (!notes.data) return <p className='text-sm text-gray-600'>This node is not in the use case.</p>
	const { node, threads } = notes.data
	return (
		<div className='flex flex-col gap-3'>
			<header>
				<div className='text-xs uppercase tracking-wide text-gray-500'>{localName(node.classification)}</div>
				<h2 className='text-base font-semibold'>
					{nodeLabel(node)} <span className='text-sm font-normal text-gray-500'>· {threads.length === 1 ? '1 note' : `${threads.length} notes`}</span>
				</h2>
			</header>
			<NoteComposer useCaseId={useCaseId} nodeId={nodeId} />
			{threads.length === 0 && <p className='text-sm text-gray-600'>No notes on this node yet.</p>}
			{threads.map(thread => (
				<ThreadView key={thread.note.nodeId} useCaseId={useCaseId} thread={thread} />
			))}
		</div>
	)
}

export default NoteViewer
