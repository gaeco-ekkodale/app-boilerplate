// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import AddCommentOutlinedIcon from '@mui/icons-material/AddCommentOutlined'
import CloseIcon from '@mui/icons-material/Close'
import SendRoundedIcon from '@mui/icons-material/SendRounded'
import { TextField } from '@mui/material'
import { useState } from 'react'
import { TEXT, TITLE, useNoteRights } from '../notesApi'
import { Action } from './Confirm'
import { submitKeys } from './keys'
import { failed, sent } from './notices'
import { useNewNote, useReply } from './writeApi'

/** A new note on the selected node: a title if the user likes, and a text. */
export const NoteComposer = ({ useCaseId, nodeId }: { useCaseId: string; nodeId: string }) => {
	const rights = useNoteRights(useCaseId)
	const create = useNewNote(useCaseId, nodeId)
	const [open, setOpen] = useState(false)
	const [title, setTitle] = useState('')
	const [text, setText] = useState('')
	const writable = rights.data?.writable ?? []
	if (!writable.includes(TEXT)) return null

	const reset = () => (setOpen(false), setTitle(''), setText(''))
	const submit = () => {
		if (!text.trim() || create.isPending) return
		create.mutate(
			{ title: title.trim() || undefined, text },
			{
				onSuccess: accepted => {
					sent('Note sent')(accepted)
					reset()
				},
				onError: failed('Writing the note'),
			},
		)
	}
	const keys = submitKeys(submit, reset)
	if (!open)
		return (
			<button
				type='button'
				className='flex cursor-text items-center gap-2 rounded-lg border border-gray-200 bg-white px-3 py-2 text-left text-sm text-gray-500 hover:border-gray-300'
				onClick={() => setOpen(true)}
			>
				<AddCommentOutlinedIcon fontSize='small' /> Write a note on this node…
			</button>
		)
	return (
		<div className='flex flex-col gap-2 rounded-lg border border-gray-200 bg-white p-3'>
			{writable.includes(TITLE) && (
				<TextField size='small' label='Title (optional)' value={title} onChange={e => setTitle(e.target.value)} onKeyDown={keys} />
			)}
			<TextField autoFocus multiline minRows={3} size='small' label='Note' value={text} onChange={e => setText(e.target.value)} onKeyDown={keys} />
			<div className='flex justify-end gap-1'>
				<Action label='Cancel (Esc)' icon={<CloseIcon fontSize='small' />} onClick={reset} />
				<Action label='Add note (Ctrl+Enter)' color='primary' icon={<SendRoundedIcon fontSize='small' />} disabled={!text.trim() || create.isPending} onClick={submit} />
			</div>
		</div>
	)
}

/** A reply to a thread: whoever reads the note and has the role editor may reply. */
export const ReplyBox = ({ useCaseId, noteId }: { useCaseId: string; noteId: string }) => {
	const reply = useReply(useCaseId, noteId)
	const [text, setText] = useState('')
	const submit = () => {
		if (!text.trim() || reply.isPending) return
		reply.mutate(text, { onSuccess: () => setText(''), onError: failed('Replying') })
	}
	return (
		<div className='flex items-end gap-2'>
			<TextField
				multiline
				maxRows={6}
				size='small'
				fullWidth
				placeholder='Reply… (Ctrl+Enter to send)'
				value={text}
				onChange={e => setText(e.target.value)}
				onKeyDown={submitKeys(submit)}
			/>
			<Action label='Reply (Ctrl+Enter)' color='primary' icon={<SendRoundedIcon fontSize='small' />} disabled={!text.trim() || reply.isPending} onClick={submit} />
		</div>
	)
}
