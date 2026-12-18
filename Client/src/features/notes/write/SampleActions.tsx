// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import AutoAwesomeOutlinedIcon from '@mui/icons-material/AutoAwesomeOutlined'
import DeleteSweepOutlinedIcon from '@mui/icons-material/DeleteSweepOutlined'
import { localName, TEXT, useNoteRights } from '../notesApi'
import { Action } from './Confirm'
import { done, failed } from './notices'
import { useSampleStatus, useSamples } from './writeApi'

const SAMPLE_STATE: Record<string, string> = {
	'waiting-for-rights': 'Samples wait until the use case may write notes',
	sending: 'Sending the samples …',
	sent: 'Samples sent',
}

/** Asks for the app's sample notes on a node of the use case, or removes them. */
export const SampleActions = ({ useCaseId }: { useCaseId: string | undefined }) => {
	const rights = useNoteRights(useCaseId)
	const status = useSampleStatus(useCaseId)
	const samples = useSamples(useCaseId)
	const writable = rights.data?.writable.includes(TEXT) ?? false
	const requested = !!status.data && status.data.state !== 'none'
	if (!requested && !writable) return null
	const missing = status.data?.notWritable.length ? ` (not writable: ${status.data.notWritable.map(localName).join(', ')})` : ''
	return (
		<>
			{requested && status.data!.state !== 'sent' && (
				<span className='text-sm text-gray-600'>
					{SAMPLE_STATE[status.data!.state]}
					{missing}
				</span>
			)}
			<Action
				label={requested ? 'Remove the sample notes' : 'Add sample notes on a node of the use case'}
				icon={requested ? <DeleteSweepOutlinedIcon /> : <AutoAwesomeOutlinedIcon />}
				disabled={!useCaseId || samples.isPending}
				onClick={() =>
					samples.mutate(requested, {
						onSuccess: () => {
							void status.refetch()
							done(requested ? 'Samples withdrawn' : 'Samples requested')
						},
						onError: failed(requested ? 'Withdrawing the samples' : 'Requesting the samples'),
					})
				}
			/>
		</>
	)
}
