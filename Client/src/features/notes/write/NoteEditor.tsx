// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import CloseIcon from '@mui/icons-material/Close'
import SendRoundedIcon from '@mui/icons-material/SendRounded'
import { TextField } from '@mui/material'
import { useEffect, useState } from 'react'
import { type Note, TEXT, TITLE, useNoteRights } from '../notesApi'
import { Action } from './Confirm'
import { submitKeys } from './keys'
import { failed, sent } from './notices'
import { useEditNote } from './writeApi'

type Props = {
	useCaseId: string
	note: Note
	/** Ends the editing; an empty note, filled in place, has none. */
	onClose?: () => void
}

/**
 * The title and text of a note, edited where they are shown, also to fill an empty note created in
 * another app. An edit sends only what changed, based on the version read; the server adds author
 * and time to a note without them. Once sent, the fields stay until the graph has the change.
 */
export const NoteEditor = ({ useCaseId, note, onClose }: Props) => {
	const rights = useNoteRights(useCaseId)
	const save = useEditNote(useCaseId)
	const [title, setTitle] = useState(note.title ?? '')
	const [text, setText] = useState(note.text ?? '')
	const [sentAt, setSentAt] = useState<number>()
	// Closes once the graph has a newer version than the one the change was based on.
	useEffect(() => {
		if (sentAt !== undefined && note.version !== sentAt) onClose?.()
	}, [note.version, sentAt, onClose])

	const writable = rights.data?.writable ?? []
	if (!writable.includes(TEXT) && !writable.includes(TITLE)) return <p className='mt-1 text-sm text-gray-500'>This note is empty.</p>
	const busy = save.isPending || sentAt !== undefined
	const titleChanged = title !== (note.title ?? '')
	const textChanged = text !== (note.text ?? '')
	const submit = () => {
		if (busy || !text.trim() || !(titleChanged || textChanged)) return
		save.mutate(
			{ nodeId: note.nodeId, basedOn: note.version, title: titleChanged ? title : undefined, text: textChanged ? text : undefined },
			{
				onSuccess: accepted => {
					sent('Note saved')(accepted)
					setSentAt(note.version)
				},
				onError: failed('Saving the note'),
			},
		)
	}
	const keys = submitKeys(submit, onClose)
	return (
		<div className='mt-2 flex flex-col gap-2'>
			<TextField
				size='small'
				label='Title (optional)'
				value={title}
				disabled={busy || !writable.includes(TITLE)}
				onChange={e => setTitle(e.target.value)}
				onKeyDown={keys}
			/>
			<TextField
				autoFocus
				multiline
				minRows={3}
				size='small'
				label='Note'
				value={text}
				disabled={busy || !writable.includes(TEXT)}
				onChange={e => setText(e.target.value)}
				onKeyDown={keys}
			/>
			<div className='flex items-center justify-end gap-1'>
				{sentAt !== undefined && <span className='text-xs text-gray-500'>Saved, shows once the graph has it…</span>}
				{onClose && <Action label='Cancel (Esc)' icon={<CloseIcon fontSize='small' />} disabled={busy} onClick={onClose} />}
				<Action
					label='Save (Ctrl+Enter)'
					color='primary'
					icon={<SendRoundedIcon fontSize='small' />}
					disabled={busy || !text.trim() || !(titleChanged || textChanged)}
					onClick={submit}
				/>
			</div>
		</div>
	)
}
