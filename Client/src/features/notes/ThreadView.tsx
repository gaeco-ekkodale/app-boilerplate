// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { useState } from 'react'
import type { PluginProps } from '../../plugin/props'
import type { Note, Reply, Thread } from './notesApi'
import { AuthorAvatar, NodeChip, When } from './parts'
import { NoteEditor, NoteMenu, ReplyBox, ReplyEditor, ReplyMenu } from './write'

/** Whether the note has no content yet, e.g. created as a node in another app. */
const isEmpty = (note: Note) => !note.title && !note.text

/**
 * The note that starts the thread, from the graph: who wrote it and when, its title and text. It is
 * edited in place; an empty note asks for its title and text right here.
 */
const NoteEntry = ({ useCaseId, note }: { useCaseId: string; note: Note }) => {
	const [editing, setEditing] = useState(false)
	const empty = isEmpty(note)
	return (
		<div className='flex gap-3'>
			<AuthorAvatar name={note.author} size={32} />
			<div className='min-w-0 flex-1'>
				<div className='flex items-center gap-2'>
					<span className='truncate text-sm font-semibold'>{note.author ?? (empty ? 'New note' : 'Unknown author')}</span>
					<When at={note.created} />
					<div className='flex-1' />
					{!editing && <NoteMenu useCaseId={useCaseId} note={note} onEdit={() => setEditing(true)} />}
				</div>
				{editing || empty ? (
					<NoteEditor useCaseId={useCaseId} note={note} onClose={editing ? () => setEditing(false) : undefined} />
				) : (
					<>
						{note.title && <h3 className='mt-1 text-base font-semibold'>{note.title}</h3>}
						{note.text && <p className='mt-1 whitespace-pre-wrap break-words text-sm text-gray-800'>{note.text}</p>}
					</>
				)}
			</div>
		</div>
	)
}

/** A reply, from the app's database; its author edits it in place. */
const ReplyEntry = ({ useCaseId, noteId, reply }: { useCaseId: string; noteId: string; reply: Reply }) => {
	const [editing, setEditing] = useState(false)
	return (
		<div className='flex gap-3'>
			<AuthorAvatar name={reply.author} size={26} />
			<div className='min-w-0 flex-1'>
				<div className='flex items-center gap-2'>
					<span className='truncate text-sm font-semibold'>{reply.author ?? 'Unknown author'}</span>
					<When at={reply.created} />
					{reply.edited && <span className='text-xs text-gray-400'>edited</span>}
					<div className='flex-1' />
					{!editing && <ReplyMenu useCaseId={useCaseId} noteId={noteId} reply={reply} onEdit={() => setEditing(true)} />}
				</div>
				{editing ? (
					<ReplyEditor useCaseId={useCaseId} noteId={noteId} reply={reply} onClose={() => setEditing(false)} />
				) : (
					<p className='mt-1 whitespace-pre-wrap break-words text-sm text-gray-800'>{reply.text}</p>
				)}
			</div>
		</div>
	)
}

type Props = {
	useCaseId: string
	thread: Thread
	/** Shows the node the thread is about; a click selects it. */
	select?: PluginProps['select']
	showAbout?: boolean
}

/** A thread: the note, its replies below, and a reply box. */
const ThreadView = ({ useCaseId, thread, select, showAbout = false }: Props) => {
	const about = thread.about
	return (
		<article className='flex flex-col gap-3 rounded-lg border border-gray-200 bg-white p-4'>
			{showAbout && (
				<div className='flex items-center gap-2 text-xs text-gray-500'>
					{about ? (
						<>
							on
							<NodeChip
								node={about}
								onClick={select && (() => select({ nodeId: about.nodeId, classification: about.classification, useCaseId }, { showViewers: true }))}
							/>
						</>
					) : (
						'on no node'
					)}
				</div>
			)}
			<NoteEntry useCaseId={useCaseId} note={thread.note} />
			{thread.replies.length > 0 && (
				<ol className='ml-4 flex flex-col gap-3 border-l-2 border-gray-100 pl-4'>
					{thread.replies.map(reply => (
						<li key={reply.id}>
							<ReplyEntry useCaseId={useCaseId} noteId={thread.note.nodeId} reply={reply} />
						</li>
					))}
				</ol>
			)}
			{!isEmpty(thread.note) && <ReplyBox useCaseId={useCaseId} noteId={thread.note.nodeId} />}
		</article>
	)
}

export default ThreadView
