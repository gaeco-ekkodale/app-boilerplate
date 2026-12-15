// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { useQuery } from '@tanstack/react-query'
import { useApi } from './client'

/** A use case assigned to the app; `name` is its ID while the server has no name for it. */
export type UseCase = { id: string; name: string }

/** `listed` is false while the server does not know the assigned use cases yet. */
export type UseCases = { listed: boolean; useCases: UseCase[] }

export const USE_CASES_KEY = 'useCases'

/** The use cases assigned to the app; asked again every 2 s until the server has listed them. */
export const useUseCases = () => {
	const { call, ready } = useApi()
	return useQuery({
		queryKey: [USE_CASES_KEY],
		queryFn: () => call<UseCases>('/api/use-cases'),
		enabled: ready,
		refetchInterval: query => (query.state.data?.listed === false ? 2000 : false),
	})
}
