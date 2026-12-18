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
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutlined'
import EditOutlinedIcon from '@mui/icons-material/EditOutlined'
import SendRoundedIcon from '@mui/icons-material/SendRounded'
import { TextField } from '@mui/material'
import { useState } from 'react'
import type { Reply } from '../notesApi'
import { Action, Confirm } from './Confirm'
import { submitKeys } from './keys'
import { done, failed } from './notices'
import { useDeleteReply, useEditReply } from './writeApi'

type Props = { useCaseId: string; noteId: string; reply: Reply }

/** Edit and delete on a reply, for its author only. */
export const ReplyMenu = ({ useCaseId, noteId, reply, onEdit }: Props & { onEdit: () => void }) => {
	const remove = useDeleteReply(useCaseId, noteId)
	const [confirming, setConfirming] = useState(false)
	if (!reply.mine) return null
	if (confirming)
		return (
			<Confirm
				question='Delete the reply?'
				busy={remove.isPending}
				onYes={() => remove.mutate(reply.id, { onSuccess: () => (setConfirming(false), done('Reply deleted')), onError: failed('Deleting') })}
				onNo={() => setConfirming(false)}
			/>
		)
	return (
		<span className='flex items-center'>
			<Action label='Edit' icon={<EditOutlinedIcon fontSize='small' />} onClick={onEdit} />
			<Action label='Delete the reply' icon={<DeleteOutlineIcon fontSize='small' />} onClick={() => setConfirming(true)} />
		</span>
	)
}

/** The text of the user's own reply, edited where it is shown; saved at once, it is the app's own data. */
export const ReplyEditor = ({ useCaseId, noteId, reply, onClose }: Props & { onClose: () => void }) => {
	const edit = useEditReply(useCaseId, noteId)
	const [text, setText] = useState(reply.text)
	const submit = () => {
		if (edit.isPending || !text.trim() || text === reply.text) return
		edit.mutate({ id: reply.id, text }, { onSuccess: () => (onClose(), done('Reply saved')), onError: failed('Saving the reply') })
	}
	return (
		<div className='mt-1 flex items-end gap-1'>
			<TextField
				autoFocus
				multiline
				maxRows={8}
				size='small'
				fullWidth
				value={text}
				onChange={event => setText(event.target.value)}
				onKeyDown={submitKeys(submit, onClose)}
			/>
			<Action label='Cancel (Esc)' icon={<CloseIcon fontSize='small' />} onClick={onClose} />
			<Action
				label='Save (Ctrl+Enter)'
				color='primary'
				icon={<SendRoundedIcon fontSize='small' />}
				disabled={edit.isPending || !text.trim() || text === reply.text}
				onClick={submit}
			/>
		</div>
	)
}
