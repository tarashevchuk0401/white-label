import { Component } from '@angular/core';
import { MatTabsModule } from '@angular/material/tabs';
import { PageShell } from '../../../shared/ui/page-shell/page-shell';
import { UserInfoTab } from './user-info-tab/user-info-tab';
import { OrderHistoryTab } from './order-history-tab/order-history-tab';

/**
 * Tabbed profile shell — User Info first and selected by default, History of orders a
 * placeholder, same pattern as admin-config-page's tab group.
 */
@Component({
  selector: 'app-profile-page',
  imports: [MatTabsModule, PageShell, UserInfoTab, OrderHistoryTab],
  templateUrl: './profile-page.html',
})
export class ProfilePage {}
