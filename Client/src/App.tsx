// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { ThemeProvider } from '@mui/material/styles'
import { QueryClientProvider } from '@tanstack/react-query'
import { queryClient } from './api/client'
import ConsumptionProgressSnackbar from './features/ConsumptionProgress/ConsumptionProgressSnackbar'
import NotesPage from './features/notes/NotesPage'
import type { PluginProps } from './plugin/props'
import { baseTheme } from './styles/muiThemes'
import './index.css'

/** The exposed module `App`: the app's page in the shell's menu (label app.mfe.exposedModule). */
const App = ({ selection, select, viewers }: PluginProps) => (
	<ThemeProvider theme={baseTheme}>
		<QueryClientProvider client={queryClient}>
			<ConsumptionProgressSnackbar />
			<NotesPage selection={selection ?? null} select={select} viewers={viewers} />
		</QueryClientProvider>
	</ThemeProvider>
)

export default App
