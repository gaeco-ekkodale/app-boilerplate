// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { Button, MenuItem, TextField } from '@mui/material'
import { useState } from 'react'
import { FOLLOWS, localName, type Note, type NoteRights, useNotes } from '../notesApi'
import NoteDialog, { type Draft } from './NoteDialog'
import { done, failed, sent } from './notices'
import { useLink, useSampleStatus, useSamples, useSaveNote, useWithdrawNote } from './writeApi'

const SAMPLE_STATE: Record<string, string> = {
	'waiting-for-rights': 'Samples wait until the use case may write notes',
	sending: 'Sending the samples …',
	sent: 'Samples sent',
}

/** Only what changed: an edit is a change, not the whole note. */
const changes = (draft: Draft, note?: Note) => ({
	nodeId: draft.nodeId,
	basedOn: draft.basedOn,
	title: draft.title !== (note?.title ?? '') ? draft.title : undefined,
	text: draft.text !== (note?.text ?? '') ? draft.text : undefined,
})

type ToolbarProps = { useCaseId: string | undefined; rights: NoteRights | undefined }

/** New note and the samples, in the toolbar of the notes page. */
export const NoteToolbarActions = ({ useCaseId, rights }: ToolbarProps) => {
	const [draft, setDraft] = useState<Draft>()
	const save = useSaveNote(useCaseId)
	const status = useSampleStatus(useCaseId)
	const samples = useSamples(useCaseId)
	const writable = rights?.writable ?? []
	const requested = !!status.data && status.data.state !== 'none'
	const missing = status.data?.notWritable.length ? ` (not writable: ${status.data.notWritable.map(localName).join(', ')})` : ''

	return (
		<>
			{requested && (
				<span className='text-sm text-gray-600'>
					{SAMPLE_STATE[status.data!.state]}
					{missing}
				</span>
			)}
			<Button
				variant='outlined'
				disabled={!useCaseId || samples.isPending || (!requested && writable.length === 0)}
				onClick={() =>
					samples.mutate(requested, {
						onSuccess: () => {
							void status.refetch()
							done(requested ? 'Samples withdrawn' : 'Samples requested')
						},
						onError: failed(requested ? 'Withdrawing the samples' : 'Requesting the samples'),
					})
				}
			>
				{requested ? 'Remove samples' : 'Add samples'}
			</Button>
			<Button variant='contained' disabled={!useCaseId || writable.length === 0} onClick={() => setDraft({ title: '', text: '' })}>
				New note
			</Button>
			{draft && (
				<NoteDialog
					draft={draft}
					writable={writable}
					saving={save.isPending}
					onClose={() => setDraft(undefined)}
					onSave={next =>
						save.mutate(changes(next), {
							onSuccess: accepted => {
								sent('Note sent')(accepted)
								setDraft(undefined)
							},
							onError: failed('Saving the note'),
						})
					}
				/>
			)}
		</>
	)
}

type RowProps = { useCaseId: string | undefined; note: Note; rights: NoteRights | undefined }

/** Edit and withdraw, on each note of the list. */
export const NoteRowActions = ({ useCaseId, note, rights }: RowProps) => {
	const [draft, setDraft] = useState<Draft>()
	const save = useSaveNote(useCaseId)
	const withdraw = useWithdrawNote(useCaseId)
	const writable = rights?.writable ?? []

	return (
		<>
			<Button
				size='small'
				variant='outlined'
				disabled={writable.length === 0}
				onClick={() => setDraft({ nodeId: note.nodeId, title: note.title ?? '', text: note.text ?? '', basedOn: note.version })}
			>
				Edit
			</Button>
			<Button
				size='small'
				variant='outlined'
				disabled={writable.length === 0 || withdraw.isPending}
				onClick={() => withdraw.mutate(note.nodeId, { onSuccess: () => done('Note withdrawn'), onError: failed('Withdrawing the note') })}
			>
				Withdraw
			</Button>
			{draft && (
				<NoteDialog
					draft={draft}
					writable={writable}
					saving={save.isPending}
					onClose={() => setDraft(undefined)}
					onSave={next =>
						save.mutate(changes(next, note), {
							onSuccess: accepted => {
								sent('Change sent')(accepted)
								setDraft(undefined)
							},
							onError: failed('Saving the note'),
						})
					}
				/>
			)}
		</>
	)
}

type LinkProps = { useCaseId: string | undefined; nodeId: string; rights: NoteRights | undefined }

/** "Follows": links this note to another note of the use case, as the app's own statement. */
export const NoteLinkActions = ({ useCaseId, nodeId, rights }: LinkProps) => {
	const notes = useNotes(useCaseId)
	const link = useLink(useCaseId, nodeId)
	const [target, setTarget] = useState('')
	const others = notes.data?.filter(n => n.nodeId !== nodeId) ?? []
	if (!rights?.writable.length || others.length === 0) return null

	return (
		<div className='flex items-center gap-2'>
			<TextField select size='small' label={`${localName(FOLLOWS)} …`} className='min-w-48' value={target} onChange={e => setTarget(e.target.value)}>
				{others.map(n => (
					<MenuItem key={n.nodeId} value={n.nodeId}>
						{n.title || 'Untitled'}
					</MenuItem>
				))}
			</TextField>
			<Button
				size='small'
				variant='outlined'
				disabled={!target || link.isPending}
				onClick={() => link.mutate({ object: target }, { onSuccess: () => done('Link sent'), onError: failed('Linking the note') })}
			>
				Link
			</Button>
		</div>
	)
}

/** Withdraws the app's own "follows"; the link stays while another source asserts it. */
export const UnlinkButton = ({ useCaseId, nodeId, object }: { useCaseId: string | undefined; nodeId: string; object: string }) => {
	const link = useLink(useCaseId, nodeId)
	return (
		<Button
			size='small'
			disabled={link.isPending}
			onClick={() => link.mutate({ object, remove: true }, { onSuccess: () => done('Link withdrawn'), onError: failed('Withdrawing the link') })}
		>
			Withdraw
		</Button>
	)
}
