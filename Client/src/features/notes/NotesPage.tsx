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
import { useUseCases } from '../../api/useCases'
import type { PluginProps } from '../../plugin/props'
import UseCasePicker from '../useCases/UseCasePicker'
import { NOTE, type Note, useNoteRights, useNotes } from './notesApi'
import { NoteRowActions, NoteToolbarActions } from './write'

/**
 * The app's page: the notes of one assigned use case, with the values the user may read. A note
 * written here goes into the app's inbox and shows once the event router applied it; the progress
 * snackbar then refetches the list.
 */
const NotesPage = ({ selection, select }: Pick<PluginProps, 'selection' | 'select'>) => {
	const current = selection ?? null
	const useCases = useUseCases()
	const [chosen, setChosen] = useState<string>()
	const useCaseId = chosen ?? current?.useCaseId ?? useCases.data?.useCases[0]?.id
	const rights = useNoteRights(useCaseId)
	const notes = useNotes(useCaseId)

	// Selecting shares the node with the viewers; showViewers opens the viewer bar.
	const open = (note: Note) => select?.({ nodeId: note.nodeId, classification: NOTE, useCaseId }, { showViewers: true })

	return (
		<div className='flex h-full min-h-full w-full flex-col gap-4 overflow-auto bg-light p-6'>
			<div className='flex flex-wrap items-center gap-3'>
				<UseCasePicker useCases={useCases.data} value={useCaseId} onChange={setChosen} />
				<div className='flex-1' />
				<NoteToolbarActions useCaseId={useCaseId} rights={rights.data} />
			</div>

			{notes.isError && <p className='text-red-700'>The notes could not be loaded: {notes.error.message}</p>}
			{notes.data?.length === 0 && <p className='text-gray-600'>No notes in this use case yet.</p>}

			<ul className='flex flex-col gap-2'>
				{notes.data?.map(note => (
					<li
						key={note.nodeId}
						className={`flex items-start gap-3 rounded-lg border border-gray-200 bg-white p-3 ${
							note.nodeId === current?.nodeId ? 'ring-2 ring-primary' : ''
						}`}
					>
						<button type='button' className='flex-1 cursor-pointer text-left' onClick={() => open(note)}>
							<div className='font-semibold'>{note.title || 'Untitled'}</div>
							{note.text && <div className='line-clamp-2 text-sm text-gray-600'>{note.text}</div>}
						</button>
						<NoteRowActions useCaseId={useCaseId} note={note} rights={rights.data} />
					</li>
				))}
			</ul>
		</div>
	)
}

export default NotesPage
