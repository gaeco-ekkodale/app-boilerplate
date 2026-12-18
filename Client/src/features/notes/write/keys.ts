// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import type { KeyboardEvent } from 'react'

/** Ctrl+Enter (Cmd+Enter on a Mac) submits, Escape cancels; for the text fields that write. */
export const submitKeys = (submit: () => void, cancel?: () => void) => (event: KeyboardEvent) => {
	if (event.key === 'Enter' && (event.ctrlKey || event.metaKey)) {
		event.preventDefault()
		submit()
	} else if (event.key === 'Escape' && cancel) {
		event.preventDefault()
		cancel()
	}
}
