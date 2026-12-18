// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import EditOutlinedIcon from '@mui/icons-material/EditOutlined'
import { type Note, TEXT, TITLE, useNoteRights } from '../notesApi'
import { Action } from './Confirm'
import { DeleteNote } from './DeleteNote'

type Props = { useCaseId: string; note: Note; onEdit: () => void }

/** Edit and delete on a note, for a user who may write notes. An empty note is filled in place, so it has no Edit. */
export const NoteMenu = ({ useCaseId, note, onEdit }: Props) => {
	const rights = useNoteRights(useCaseId)
	const writable = rights.data?.writable ?? []
	const editable = (!!note.title || !!note.text) && (writable.includes(TITLE) || writable.includes(TEXT))
	return (
		<span className='flex items-center'>
			{editable && <Action label='Edit' icon={<EditOutlinedIcon fontSize='small' />} onClick={onEdit} />}
			<DeleteNote useCaseId={useCaseId} noteId={note.nodeId} />
		</span>
	)
}
