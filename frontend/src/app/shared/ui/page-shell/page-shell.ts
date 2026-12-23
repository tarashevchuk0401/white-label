import { Component, input } from '@angular/core';

/**
 * Centers and bounds a routed page's content so it doesn't run flush to the viewport edge.
 * Presentation-only — no injected services. See design.md Decision 1, which anticipated exactly
 * this kind of growth ("a single typed place to grow... without touching every page's CSS again").
 * `wide` widens the max-width for pages whose content (e.g. a sidebar + cards layout) needs more
 * room than the default form-width pages.
 */
@Component({
  selector: 'app-page-shell',
  templateUrl: './page-shell.html',
  styleUrl: './page-shell.scss',
})
export class PageShell {
  readonly wide = input(false);
}
