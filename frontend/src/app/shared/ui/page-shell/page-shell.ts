import { Component } from '@angular/core';

/**
 * Centers and bounds a routed page's content so it doesn't run flush to the viewport edge.
 * Presentation-only — no inputs, no injected services. See design.md Decision 1.
 */
@Component({
  selector: 'app-page-shell',
  templateUrl: './page-shell.html',
  styleUrl: './page-shell.scss',
})
export class PageShell {}
