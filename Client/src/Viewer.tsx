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
import NoteViewer from './features/notes/NoteViewer'
import ProgressSnackbar from './features/progress/ProgressSnackbar'
import type { ViewerProps } from './plugin/props'
import { baseTheme } from './styles/muiThemes'
import './index.css'

/** The exposed module `Viewer`: a tab in the PluginHost's viewer bar (label app.mfe.exposedModule). */
const Viewer = ({ selection, select }: ViewerProps) => (
	<ThemeProvider theme={baseTheme}>
		<QueryClientProvider client={queryClient}>
			{/* Shows the notices (notify) when the viewer runs without the App. */}
			<ProgressSnackbar />
			<NoteViewer selection={selection ?? null} select={select} />
		</QueryClientProvider>
	</ThemeProvider>
)

export default Viewer
