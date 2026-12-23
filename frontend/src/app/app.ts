import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AppToolbar } from './shell/app-toolbar/app-toolbar';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, AppToolbar],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {}
