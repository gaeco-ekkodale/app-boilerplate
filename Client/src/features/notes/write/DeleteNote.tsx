// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import DeleteOutlineIcon from '@mui/icons-material/DeleteOutlined'
import { useState } from 'react'
import { useNoteRights } from '../notesApi'
import { Action, Confirm } from './Confirm'
import { done, failed } from './notices'
import { useDeleteNote } from './writeApi'

/** Deletes a note for everyone, with its replies, after asking once more; for a user who may write notes. */
export const DeleteNote = ({ useCaseId, noteId }: { useCaseId: string; noteId: string }) => {
	const rights = useNoteRights(useCaseId)
	const remove = useDeleteNote(useCaseId)
	const [confirming, setConfirming] = useState(false)
	if (!rights.data?.writable.length) return null
	if (confirming)
		return (
			<Confirm
				question='Delete the note and its replies?'
				busy={remove.isPending}
				onYes={() => remove.mutate(noteId, { onSuccess: () => (setConfirming(false), done('Note deleted')), onError: failed('Deleting') })}
				onNo={() => setConfirming(false)}
			/>
		)
	return <Action label='Delete the note' icon={<DeleteOutlineIcon fontSize='small' />} onClick={() => setConfirming(true)} />
}
