// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { Autocomplete, CircularProgress, TextField, Tooltip } from '@mui/material'
import type { UseCases } from '../../api/useCases'

type Props = { useCases: UseCases | undefined; value: string | undefined; onChange: (useCaseId: string) => void }

/**
 * The use cases assigned to the app, the reference pattern of the platform guide (05, "Assigned use
 * cases"). Looks like the selector of the core apps: on the left of the header, searchable.
 */
const UseCasePicker = ({ useCases, value, onChange }: Props) => {
	if (!useCases?.listed)
		return (
			<span className='flex items-center gap-2 text-sm text-gray-500'>
				<CircularProgress size={16} /> Reading the use cases …
			</span>
		)
	const assigned = useCases.useCases
	if (assigned.length === 0)
		return (
			<Tooltip title='An admin assigns a use case to this app in Platform Config.'>
				<span className='text-sm text-gray-500'>No use case assigned</span>
			</Tooltip>
		)
	return (
		<Autocomplete
			className='w-[260px]'
			value={assigned.find(useCase => useCase.id === value) ?? null}
			options={assigned}
			getOptionLabel={useCase => useCase.name}
			isOptionEqualToValue={(option, chosen) => option.id === chosen.id}
			disableClearable={!!value}
			noOptionsText='No use case available'
			onChange={(_event, useCase) => useCase && onChange(useCase.id)}
			renderInput={params => (
				<TextField
					{...params}
					size='small'
					placeholder='Choose a use case'
					sx={{ '& .MuiOutlinedInput-root': { height: 36, borderRadius: '8px', fontSize: 14, fontWeight: 600 } }}
				/>
			)}
		/>
	)
}

export default UseCasePicker
