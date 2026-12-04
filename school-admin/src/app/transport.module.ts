import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Transport Components
import { BusRouteListComponent } from './transport/routes/bus-route-list.component';
import { BusRouteSaveComponent } from './transport/routes/bus-route-save.component';
import { BusListComponent } from './transport/buses/bus-list.component';
import { BusSaveComponent } from './transport/buses/bus-save.component';
import { BusAssignmentListComponent } from './transport/assignments/bus-assignment-list.component';
import { BusAssignmentAssignComponent } from './transport/assignments/bus-assignment-assign.component';
import { TripListComponent } from './transport/trips/trip-list.component';
import { TripDetailsComponent } from './transport/trips/trip-details.component';

/** The /transport/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'routes', component: BusRouteListComponent, data: {extraParameter: 'transportMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'routes/save', component: BusRouteSaveComponent, data: {extraParameter: 'transportMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'routes/save/:id', component: BusRouteSaveComponent, data: {extraParameter: 'transportMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'buses', component: BusListComponent, data: {extraParameter: 'transportMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'buses/save', component: BusSaveComponent, data: {extraParameter: 'transportMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'buses/save/:id', component: BusSaveComponent, data: {extraParameter: 'transportMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'assignments', component: BusAssignmentListComponent, data: {extraParameter: 'transportMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'assignments/assign', component: BusAssignmentAssignComponent, data: {extraParameter: 'transportMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'trips', component: TripListComponent, data: {extraParameter: 'transportMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'trips/:id', component: TripDetailsComponent, data: {extraParameter: 'transportMenu'}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [
    BusRouteListComponent,
    BusRouteSaveComponent,
    BusListComponent,
    BusSaveComponent,
    BusAssignmentListComponent,
    BusAssignmentAssignComponent,
    TripListComponent,
    TripDetailsComponent
  ],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)
  ],
  exports: [
    BusRouteListComponent,
    BusRouteSaveComponent,
    BusListComponent,
    BusSaveComponent,
    BusAssignmentListComponent,
    BusAssignmentAssignComponent,
    TripListComponent,
    TripDetailsComponent
  ]
})
export class TransportModule { }
