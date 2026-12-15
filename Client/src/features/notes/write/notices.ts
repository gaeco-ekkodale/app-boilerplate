// Copyright (c) 2025 Ekkodale GmbH. All rights reserved.
//
// This file is part of the gaeco platform system.
//
// Use of this file is governed by the terms of the license
// in LICENSE.md at the root of this repository.
// Unauthorized copying, modification, distribution, or use of this file,
// via any medium, is strictly prohibited except as expressly permitted
// under that license.

import { ApiError } from '../../../api/client'
import { notify } from '../../progress/progressBoard'
import { localName } from '../notesApi'
import type { WriteAccepted } from './writeApi'

/** A failed write as a notice: the server's reason, or the missing role. */
export const failed = (what: string) => (error: Error) =>
	notify({
		severity: 'error',
		title:
			error instanceof ApiError && error.status === 403 && !error.problem
				? `${what} needs the role editor of this app.`
				: `${what} failed: ${error.message}`,
	})

/** A write the server accepted; it shows once read back, which the progress line reports. */
export const sent = (title: string) => (accepted?: WriteAccepted) =>
	notify(
		accepted?.skipped.length
			? { severity: 'warning', title, detail: `Not sent, you may not write: ${accepted.skipped.map(localName).join(', ')}` }
			: { severity: 'success', title },
	)

/** A write without anything to report beyond that it went out. */
export const done = (title: string) => notify({ severity: 'success', title })
