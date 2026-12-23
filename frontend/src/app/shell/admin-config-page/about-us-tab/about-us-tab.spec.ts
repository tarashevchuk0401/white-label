import { TestBed } from '@angular/core/testing';
import { AboutUsTab } from './about-us-tab';

describe('AboutUsTab', () => {
  it('renders placeholder content', () => {
    TestBed.configureTestingModule({});
    const fixture = TestBed.createComponent(AboutUsTab);
    fixture.detectChanges();

    expect(
      fixture.nativeElement.querySelector('[data-testid="about-us-tab-placeholder"]'),
    ).toBeTruthy();
  });
});
