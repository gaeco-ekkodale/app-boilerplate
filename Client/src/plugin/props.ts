// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import type { ComponentType } from 'react'

// The props the PluginHost passes to every plugin, App and Viewer alike: a copy of the PluginHost's
// Client/src/context/PluginProps.tsx. A PluginHost without a viewer bar passes only some of them, so
// read them defensively: `selection ?? null`, `select?.(…)`, `viewers ?? []`, `showFile ? … : …`.

export type SnackbarSeverity = 'info' | 'success' | 'warning' | 'error'

export type SnackbarOptions = {
	actionLabel?: string
	onAction?: () => void
	autoHideDuration?: number
	persist?: boolean
}

/** A notice of the host. The plugin shows its own with `notify` (features/progress/progressBoard). */
export type SnackbarContextType = (message: string, severity?: SnackbarSeverity, options?: SnackbarOptions) => void

/** What is selected now, shared by the App and the viewers; mirrored in the URL (`?node=…&classification=…&useCase=…`). */
export type Selection = { nodeId: string; classification?: string; useCaseId?: string }

/** A file to show; an app passes a file it owns as a `blob:` URL. */
export type FileRef = { url: string; format?: string; mimeType?: string; title?: string }

export type SelectOptions = {
	/** Opens the viewer bar next to the app. */
	showViewers?: boolean
	/** The viewer to show in the bar, by its plugin id `<client id>/<module>`, e.g. `app-boilerplate/Viewer`. */
	viewer?: string
}

/** A viewer the host can show, for an app that marks what has something to show. */
export type ViewerInfo = {
	id: string
	title: string
	/** Classification IRIs; a trailing `*` matches a prefix. */
	classifications: string[]
	formats: string[]
	indicator?: { direction: 'incoming' | 'outgoing'; relation: string }
}

export type PluginProps = {
	showSnackbar?: SnackbarContextType
	/** What is selected now, shared by the App and the viewers. */
	selection: Selection | null
	/** Changes the selection; `showViewers` opens the viewer bar. */
	select: (selection: Selection | null, options?: SelectOptions) => void
	/** Shows a file in the matching format viewer (PDF, IFC …). */
	FileViewer: ComponentType<{ file: FileRef }>
	/** Opens the viewer bar on a tab with the file; the next file replaces it, null removes it. */
	showFile?: (file: FileRef | null) => void
	/** The viewers the user may open. */
	viewers?: ViewerInfo[]
}

/** A format viewer gets the file as well. */
export type ViewerProps = PluginProps & { file?: FileRef }
