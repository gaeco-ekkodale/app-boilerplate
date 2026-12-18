// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import ChatBubbleOutlineIcon from '@mui/icons-material/ChatBubbleOutlineOutlined'
import LinkOffIcon from '@mui/icons-material/LinkOff'
import SearchIcon from '@mui/icons-material/Search'
import { Divider, InputAdornment, TextField } from '@mui/material'
import { type ReactNode, useMemo, useState } from 'react'
import { useUseCases } from '../../api/useCases'
import type { PluginProps } from '../../plugin/props'
import UseCasePicker from '../useCases/UseCasePicker'
import { IS_ABOUT, localName, NOTE, type ThreadSummary, useThread, useThreads } from './notesApi'
import { AuthorAvatar, NodeChip, When } from './parts'
import ThreadView from './ThreadView'
import { DeleteNote, SampleActions } from './write'

type Props = Pick<PluginProps, 'selection' | 'select' | 'viewers'>

/** Whether a thread matches the search: its title, text, author or the node it is about. */
const matches = (thread: ThreadSummary, query: string) => {
	const needle = query.trim().toLowerCase()
	if (!needle) return true
	const { note, about } = thread
	return [note.title, note.text, note.author, about?.name, about && localName(about.classification)].some(value =>
		value?.toLowerCase().includes(needle),
	)
}

/**
 * The app's page: an overview of the threads of one assigned use case, the last active first, with a
 * search, and the opened thread next to it to read and reply. A note is written on a node, so new
 * threads start in the viewer bar next to a selected node; a click on the node of a thread selects it.
 */
const NotesPage = ({ selection, select, viewers }: Props) => {
	const current = selection ?? null
	const useCases = useUseCases()
	const [chosen, setChosen] = useState<string>()
	const useCaseId = chosen ?? current?.useCaseId ?? useCases.data?.useCases[0]?.id
	const threads = useThreads(useCaseId)
	const [query, setQuery] = useState('')
	const [opened, setOpened] = useState<string>()
	const openId = opened ?? (current?.classification === NOTE ? current.nodeId : undefined)
	const shown = useMemo(() => threads.data?.filter(t => matches(t, query)) ?? [], [threads.data, query])

	// The viewer of this app is the one marking nodes with notes: open the bar on it, not on another one.
	const viewer = viewers?.find(v => v.indicator?.relation === IS_ABOUT)?.id
	const selectNode = (nodeId: string, classification: string) =>
		select?.({ nodeId, classification, useCaseId }, { showViewers: true, viewer })

	return (
		<div className='flex h-full min-h-full w-full flex-col bg-light'>
			{/* Like the header of the core apps: the title, the use case on the left, the actions on the right. */}
			<header className='flex min-h-[60px] flex-wrap items-center gap-3 border-b border-gray-200 bg-white px-4 py-2'>
				<h1 className='text-lg font-bold'>Notes</h1>
				<Divider orientation='vertical' flexItem sx={{ my: 1 }} />
				<UseCasePicker useCases={useCases.data} value={useCaseId} onChange={id => (setChosen(id), setOpened(undefined))} />
				{threads.data && (
					<span className='text-sm text-gray-500'>{threads.data.length === 1 ? '1 thread' : `${threads.data.length} threads`}</span>
				)}
				<div className='flex-1' />
				<TextField
					size='small'
					placeholder='Search notes'
					value={query}
					onChange={event => setQuery(event.target.value)}
					sx={{ '& .MuiOutlinedInput-root': { height: 36, borderRadius: '8px' } }}
					slotProps={{
						input: {
							startAdornment: (
								<InputAdornment position='start'>
									<SearchIcon fontSize='small' />
								</InputAdornment>
							),
						},
					}}
				/>
				<SampleActions useCaseId={useCaseId} />
			</header>
			<div className='flex min-h-0 flex-1'>
				<section className='flex w-full max-w-md shrink-0 flex-col gap-2 overflow-auto border-r border-gray-200 p-4'>
					{threads.isError && <p className='text-sm text-red-700'>The notes could not be loaded: {threads.error.message}</p>}
					{threads.data?.length === 0 && (
						<div className='rounded-lg border border-dashed border-gray-300 bg-white p-4 text-sm text-gray-600'>
							<p className='font-semibold text-gray-800'>No notes in this use case yet.</p>
							<p className='mt-1'>
								Notes are written on nodes: select a building, a room or a document in another app and open the tab Notes in the
								viewer bar.
							</p>
						</div>
					)}
					{threads.data && threads.data.length > 0 && shown.length === 0 && <p className='text-sm text-gray-600'>No note matches.</p>}
					{shown.map(thread => (
						<ThreadCard
							key={thread.note.nodeId}
							thread={thread}
							active={thread.note.nodeId === openId}
							onOpen={() => setOpened(thread.note.nodeId)}
							onSelectNode={selectNode}
							actions={useCaseId && <DeleteNote useCaseId={useCaseId} noteId={thread.note.nodeId} />}
						/>
					))}
				</section>
				<section className='min-w-0 flex-1 overflow-auto p-6'>
					{useCaseId && openId ? (
						<OpenThread useCaseId={useCaseId} nodeId={openId} onSelectNode={selectNode} />
					) : (
						<p className='mt-12 text-center text-sm text-gray-500'>Open a thread to read it and reply.</p>
					)}
				</section>
			</div>
		</div>
	)
}

type CardProps = {
	thread: ThreadSummary
	active: boolean
	onOpen: () => void
	onSelectNode: (nodeId: string, classification: string) => void
	/** Actions on the note, e.g. delete; a click on them does not open the thread. */
	actions?: ReactNode
}

/** A thread in the list: who started it, the last activity, the start of the text, its node and replies. A click opens it. */
const ThreadCard = ({ thread, active, onOpen, onSelectNode, actions }: CardProps) => {
	const { note, about, replies } = thread
	return (
		<div
			role='button'
			tabIndex={0}
			aria-pressed={active}
			onClick={onOpen}
			onKeyDown={event => {
				if (event.key !== 'Enter' && event.key !== ' ') return
				event.preventDefault()
				onOpen()
			}}
			className={`flex cursor-pointer flex-col gap-2 rounded-lg border bg-white p-3 text-left outline-none focus-visible:ring-2 focus-visible:ring-primary ${active ? 'border-primary ring-1 ring-primary' : 'border-gray-200 hover:border-gray-300 hover:shadow-sm'}`}
		>
			<div className='flex items-center gap-2'>
				<AuthorAvatar name={note.author} size={24} />
				<span className='truncate text-sm font-medium'>{note.author ?? 'Unknown author'}</span>
				<div className='flex-1' />
				<When at={thread.lastActivity} />
			</div>
			<div className='font-semibold'>{note.title || note.text?.split('\n')[0] || 'Untitled'}</div>
			{note.title && note.text && <div className='line-clamp-2 text-sm text-gray-600'>{note.text}</div>}
			<div className='flex items-center gap-2 text-xs text-gray-500'>
				{about ? (
					// The chip selects the node instead of opening the thread.
					<span onClick={event => event.stopPropagation()} onKeyDown={event => event.stopPropagation()}>
						<NodeChip node={about} onClick={() => onSelectNode(about.nodeId, about.classification)} />
					</span>
				) : (
					<span className='flex items-center gap-1'>
						<LinkOffIcon sx={{ fontSize: 16 }} /> on no node
					</span>
				)}
				<div className='flex-1' />
				<span className='flex items-center gap-1' title={replies === 1 ? '1 reply' : `${replies} replies`}>
					<ChatBubbleOutlineIcon sx={{ fontSize: 16 }} /> {replies}
				</span>
				{actions && (
					<span onClick={event => event.stopPropagation()} onKeyDown={event => event.stopPropagation()}>
						{actions}
					</span>
				)}
			</div>
		</div>
	)
}

type OpenProps = { useCaseId: string; nodeId: string; onSelectNode: (nodeId: string, classification: string) => void }

const OpenThread = ({ useCaseId, nodeId, onSelectNode }: OpenProps) => {
	const thread = useThread(useCaseId, nodeId)
	if (thread.isPending) return <p className='text-sm text-gray-500'>Loading…</p>
	if (thread.isError) return <p className='text-sm text-red-700'>The thread could not be loaded: {thread.error.message}</p>
	if (!thread.data) return <p className='text-sm text-gray-500'>This note is no longer in the use case.</p>
	return (
		<div className='mx-auto max-w-3xl'>
			<ThreadView
				useCaseId={useCaseId}
				thread={thread.data}
				showAbout
				select={selection => selection && onSelectNode(selection.nodeId, selection.classification ?? '')}
			/>
		</div>
	)
}

export default NotesPage
