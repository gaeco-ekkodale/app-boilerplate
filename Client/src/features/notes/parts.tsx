// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { Avatar, Chip, Tooltip } from '@mui/material'
import { localName, type NodeRef, nodeLabel } from './notesApi'

const relative = new Intl.RelativeTimeFormat('en', { numeric: 'auto' })
const STEPS: [Intl.RelativeTimeFormatUnit, number][] = [
	['year', 365 * 24 * 3600],
	['month', 30 * 24 * 3600],
	['week', 7 * 24 * 3600],
	['day', 24 * 3600],
	['hour', 3600],
	['minute', 60],
]

/** "5 minutes ago", with the full time as a tooltip. */
export const When = ({ at }: { at: string | null | undefined }) => {
	if (!at) return null
	const date = new Date(at)
	const seconds = (date.getTime() - Date.now()) / 1000
	const [unit, size] = STEPS.find(([, size]) => Math.abs(seconds) >= size) ?? ['second', 1]
	const text = unit === 'second' ? 'just now' : relative.format(Math.round(seconds / size), unit)
	return (
		<Tooltip title={date.toLocaleString('en')}>
			<time dateTime={at} className='text-xs text-gray-500'>
				{text}
			</time>
		</Tooltip>
	)
}

/** The initials of the author on the host's primary colour. */
export const AuthorAvatar = ({ name, size = 32 }: { name: string | null; size?: number }) => {
	const initials = (name ?? '?')
		.split(/\s+/)
		.filter(Boolean)
		.slice(0, 2)
		.map(part => part[0]!.toUpperCase())
		.join('')
	return (
		<Avatar sx={{ width: size, height: size, fontSize: size * 0.4, bgcolor: 'primary.main' }} aria-hidden>
			{initials || '?'}
		</Avatar>
	)
}

/** A node of any classification as a chip; a click selects it. */
export const NodeChip = ({ node, onClick }: { node: NodeRef; onClick?: () => void }) => (
	<Chip
		size='small'
		variant='outlined'
		onClick={onClick}
		label={
			<span>
				<span className='text-gray-500'>{localName(node.classification)}</span>
				{node.name && <span className='font-medium'> {nodeLabel(node)}</span>}
			</span>
		}
	/>
)
