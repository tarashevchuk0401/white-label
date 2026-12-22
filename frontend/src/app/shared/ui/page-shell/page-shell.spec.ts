import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PageShell } from './page-shell';

@Component({
  imports: [PageShell],
  template: `<app-page-shell><p data-testid="child">Hello</p></app-page-shell>`,
})
class HostComponent {}

describe('PageShell', () => {
  it('renders its projected content', () => {
    TestBed.configureTestingModule({ imports: [HostComponent] });
    const fixture = TestBed.createComponent(HostComponent);
    fixture.detectChanges();

    const child = fixture.nativeElement.querySelector('[data-testid="child"]');
    expect(child?.textContent).toBe('Hello');
  });
});
