import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Reports (src/app/reports)
import { StudentsStatusReportComponent } from './reports/students-status/students-status-report.component';
import { ExpensesReportComponent } from './reports/expenses/expenses-report.component';
import { IncomeReportComponent } from './reports/income/income-report.component';
import { AttendanceReportComponent } from './reports/attendance/attendance-report.component';
import { ReviewsReportComponent } from './reports/reviews/reviews-report.component';
import { ExamResultsReportComponent } from './reports/exam-results/exam-results-report.component';
import { TransportReportComponent } from './reports/transport/transport-report.component';

/** The /reports/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'students-status', component: StudentsStatusReportComponent, data: {extraParameter: 'reportsMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'expenses', component: ExpensesReportComponent, data: {extraParameter: 'reportsMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'income', component: IncomeReportComponent, data: {extraParameter: 'reportsMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'attendance', component: AttendanceReportComponent, data: {extraParameter: 'reportsMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'reviews', component: ReviewsReportComponent, data: {extraParameter: 'reportsMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'exam-results', component: ExamResultsReportComponent, data: {extraParameter: 'reportsMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'transport', component: TransportReportComponent, data: {extraParameter: 'reportsMenu'}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [StudentsStatusReportComponent, ExpensesReportComponent, IncomeReportComponent, AttendanceReportComponent, ReviewsReportComponent, ExamResultsReportComponent, TransportReportComponent],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)],
  exports: [StudentsStatusReportComponent, ExpensesReportComponent, IncomeReportComponent, AttendanceReportComponent, ReviewsReportComponent, ExamResultsReportComponent, TransportReportComponent]
})
export class ReportsModule { }
