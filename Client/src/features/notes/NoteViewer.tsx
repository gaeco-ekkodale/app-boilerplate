// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import type { Selection, ViewerProps } from '../../plugin/props'
import { FOLLOWS, localName, NOTE, type NoteLink, useNote, useNoteLinks, useNoteRights } from './notesApi'
import { NoteLinkActions, UnlinkButton } from './write'

/** How a link reads from this note: "follows" outgoing, "followed by" incoming. */
const label = (link: NoteLink) => (link.outgoing ? localName(link.predicate) : `${localName(link.predicate)} (incoming)`)

/**
 * The viewer of a note in the PluginHost's viewer bar: plain, without a header of its own. The
 * PluginHost shows it for a selected node whose classification the label
 * app.mfe.viewer.classifications names. Its links come from the graph, whoever wrote them.
 */
const NoteViewer = ({ selection, select }: Pick<ViewerProps, 'selection' | 'select'>) => {
	const current = selection ?? null
	const isNote = !!current && (!current.classification || current.classification === NOTE)
	const useCaseId = isNote ? current.useCaseId : undefined
	const nodeId = isNote ? current.nodeId : undefined
	const note = useNote(useCaseId, nodeId)
	const links = useNoteLinks(useCaseId, nodeId)
	const rights = useNoteRights(useCaseId)

	// A click in the viewer selects the other node; the app follows the selection.
	const show = (link: NoteLink) =>
		select?.({ nodeId: link.nodeId, classification: link.classification, useCaseId } satisfies Selection)

	const message = !isNote
		? 'Select a note.'
		: !current.useCaseId
			? 'The selection names no use case.'
			: note.isPending
				? 'Loading…'
				: note.isError
					? `The note could not be loaded: ${note.error.message}`
					: !note.data
						? 'This note is not in the use case.'
						: undefined

	return (
		<div className='h-full w-full overflow-auto bg-white p-4'>
			{message ? (
				<p className='text-sm text-gray-600'>{message}</p>
			) : (
				<article className='flex flex-col gap-3'>
					<h3 className='text-base font-semibold'>{note.data?.title || 'Untitled'}</h3>
					<p className='whitespace-pre-wrap text-sm'>{note.data?.text}</p>
					<p className='text-xs text-gray-500'>Version {note.data?.version}</p>

					<h4 className='mt-2 text-sm font-semibold'>Links</h4>
					{links.data?.length === 0 && <p className='text-sm text-gray-600'>No links.</p>}
					<ul className='flex flex-col gap-1 text-sm'>
						{links.data?.map(link => (
							<li key={`${link.predicate}|${link.outgoing}|${link.nodeId}`} className='flex items-center gap-2'>
								<span className='text-gray-600'>{label(link)}</span>
								<button type='button' className='cursor-pointer text-primary underline' onClick={() => show(link)}>
									{link.title || localName(link.classification)}
								</button>
								{link.outgoing && link.predicate === FOLLOWS && <UnlinkButton useCaseId={useCaseId} nodeId={nodeId!} object={link.nodeId} />}
							</li>
						))}
					</ul>
					<NoteLinkActions useCaseId={useCaseId} nodeId={nodeId!} rights={rights.data} />
				</article>
			)}
		</div>
	)
}

export default NoteViewer
