// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import CheckIcon from '@mui/icons-material/Check'
import CloseIcon from '@mui/icons-material/Close'
import { IconButton, Tooltip } from '@mui/material'
import type { ReactElement } from 'react'

/** An icon button with its label as a tooltip and for screen readers. */
export const Action = ({ label, icon, onClick, disabled, color }: {
	label: string
	icon: ReactElement
	onClick: () => void
	disabled?: boolean
	color?: 'primary' | 'error'
}) => (
	<Tooltip title={label}>
		<span>
			<IconButton size='small' aria-label={label} color={color} disabled={disabled} onClick={onClick}>
				{icon}
			</IconButton>
		</span>
	</Tooltip>
)

/** Asks once more before deleting. */
export const Confirm = ({ question, busy, onYes, onNo }: { question: string; busy: boolean; onYes: () => void; onNo: () => void }) => (
	<span className='flex items-center gap-1 text-xs text-gray-600'>
		{question}
		<Action label='Delete' color='error' icon={<CheckIcon fontSize='small' />} disabled={busy} onClick={onYes} />
		<Action label='Keep' icon={<CloseIcon fontSize='small' />} onClick={onNo} />
	</span>
)
