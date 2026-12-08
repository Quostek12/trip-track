import { Component } from '@angular/core';
import { RouterModule } from '@angular/router';
import {Navbar} from "./components/navbar";

@Component({
  imports: [RouterModule, Navbar],
  selector: 'app-root',
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected title = 'shell';
}
