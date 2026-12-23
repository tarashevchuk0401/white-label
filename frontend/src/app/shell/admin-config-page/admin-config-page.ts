import { Component } from '@angular/core';
import { MatTabsModule } from '@angular/material/tabs';
import { ModuleEnabledDirective } from '../../core/tenant/module-enabled.directive';
import { ThemeSettingsPage } from '../theme-settings-page/theme-settings-page';
import { MenuAdmin } from '../../features/menu/admin/menu-admin/menu-admin';
import { AboutUsTab } from './about-us-tab/about-us-tab';
import { InfoTab } from './info-tab/info-tab';
import { PageShell } from '../../shared/ui/page-shell/page-shell';

/**
 * Tabbed admin configuration shell — Theme always present, Menu/About us/Info gated the same way
 * the toolbar gates its own nav buttons (same directive, same module-name strings). See
 * design.md "Tabs are gated with the exact same *appModuleEnabled directive the toolbar uses".
 */
@Component({
  selector: 'app-admin-config-page',
  imports: [MatTabsModule, ModuleEnabledDirective, ThemeSettingsPage, MenuAdmin, AboutUsTab, InfoTab, PageShell],
  templateUrl: './admin-config-page.html',
})
export class AdminConfigPage {}
