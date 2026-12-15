// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField } from '@mui/material'
import { useState } from 'react'
import { TEXT, TITLE } from '../notesApi'

export type Draft = { nodeId?: string; title: string; text: string; basedOn?: number }

type Props = { draft: Draft; writable: string[]; saving: boolean; onSave: (draft: Draft) => void; onClose: () => void }

/** A new note or an edit; a field the user may not write is read-only. */
const NoteDialog = ({ draft: initial, writable, saving, onSave, onClose }: Props) => {
	const [draft, setDraft] = useState(initial)
	return (
		<Dialog open onClose={onClose} fullWidth maxWidth='sm'>
			<DialogTitle>{draft.nodeId ? 'Edit note' : 'New note'}</DialogTitle>
			<DialogContent className='flex flex-col gap-4'>
				<TextField
					autoFocus
					margin='dense'
					label='Title'
					value={draft.title}
					disabled={!writable.includes(TITLE)}
					onChange={event => setDraft({ ...draft, title: event.target.value })}
				/>
				<TextField
					multiline
					minRows={4}
					label='Text'
					value={draft.text}
					disabled={!writable.includes(TEXT)}
					onChange={event => setDraft({ ...draft, text: event.target.value })}
				/>
			</DialogContent>
			<DialogActions>
				<Button variant='outlined' onClick={onClose}>
					Cancel
				</Button>
				<Button variant='contained' disabled={saving} onClick={() => onSave(draft)}>
					Save
				</Button>
			</DialogActions>
		</Dialog>
	)
}

export default NoteDialog
