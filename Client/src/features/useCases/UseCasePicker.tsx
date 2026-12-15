// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { MenuItem, TextField } from '@mui/material'
import type { UseCases } from '../../api/useCases'

type Props = { useCases: UseCases | undefined; value: string | undefined; onChange: (useCaseId: string) => void }

/** The use cases assigned to the app, the reference pattern of the platform guide (05, "Assigned use cases"). */
const UseCasePicker = ({ useCases, value, onChange }: Props) => {
	const listed = useCases?.listed ?? false
	const assigned = useCases?.useCases
	return (
		<TextField
			select
			size='small'
			label='Use case'
			className='min-w-64'
			value={value ?? ''}
			onChange={event => onChange(event.target.value)}
			disabled={!assigned?.length}
			helperText={
				useCases && !listed
					? 'Reading the use cases assigned to this app …'
					: listed && assigned?.length === 0
						? 'No use case is assigned to this app: an admin assigns one in Platform Config.'
						: undefined
			}
		>
			{assigned?.map(useCase => (
				<MenuItem key={useCase.id} value={useCase.id}>
					{useCase.name}
				</MenuItem>
			))}
		</TextField>
	)
}

export default UseCasePicker
