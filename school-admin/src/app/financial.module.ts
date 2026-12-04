import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Financial Components
import { ExpenseCategoryListComponent } from './financial/expense-categories/expense-category-list.component';
import { ExpenseCategorySaveComponent } from './financial/expense-categories/expense-category-save.component';
import { RevenueCategoryListComponent } from './financial/revenue-categories/revenue-category-list.component';
import { RevenueCategorySaveComponent } from './financial/revenue-categories/revenue-category-save.component';
import { ExpenseListComponent } from './financial/expenses/expense-list.component';
import { ExpenseSaveComponent } from './financial/expenses/expense-save.component';
import { RevenueListComponent } from './financial/revenues/revenue-list.component';
import { RevenueSaveComponent } from './financial/revenues/revenue-save.component';
import { FeeListComponent } from './financial/fees/fee-list.component';
import { FeeSaveComponent } from './financial/fees/fee-save.component';
import { StudentFeeListComponent } from './financial/student-fees/student-fee-list.component';
import { StudentFeeAssignComponent } from './financial/student-fees/student-fee-assign.component';

/** The /financial/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'expense-categories', component: ExpenseCategoryListComponent, data: {extraParameter: 'financialMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'expense-categories/save', component: ExpenseCategorySaveComponent, data: {extraParameter: 'financialMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'expense-categories/save/:id', component: ExpenseCategorySaveComponent, data: {extraParameter: 'financialMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'revenue-categories', component: RevenueCategoryListComponent, data: {extraParameter: 'financialMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'revenue-categories/save', component: RevenueCategorySaveComponent, data: {extraParameter: 'financialMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'revenue-categories/save/:id', component: RevenueCategorySaveComponent, data: {extraParameter: 'financialMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'expenses', component: ExpenseListComponent, data: {extraParameter: 'financialMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'expenses/save', component: ExpenseSaveComponent, data: {extraParameter: 'financialMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'expenses/save/:id', component: ExpenseSaveComponent, data: {extraParameter: 'financialMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'revenues', component: RevenueListComponent, data: {extraParameter: 'financialMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'revenues/save', component: RevenueSaveComponent, data: {extraParameter: 'financialMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'revenues/save/:id', component: RevenueSaveComponent, data: {extraParameter: 'financialMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'fees', component: FeeListComponent, data: {extraParameter: 'financialMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'fees/save', component: FeeSaveComponent, data: {extraParameter: 'financialMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'fees/save/:id', component: FeeSaveComponent, data: {extraParameter: 'financialMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'student-fees', component: StudentFeeListComponent, data: {extraParameter: 'financialMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'student-fees/student/:studentId', component: StudentFeeListComponent, data: {extraParameter: 'financialMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'student-fees/assign', component: StudentFeeAssignComponent, data: {extraParameter: 'financialMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [
    ExpenseCategoryListComponent,
    ExpenseCategorySaveComponent,
    RevenueCategoryListComponent,
    RevenueCategorySaveComponent,
    ExpenseListComponent,
    ExpenseSaveComponent,
    RevenueListComponent,
    RevenueSaveComponent,
    FeeListComponent,
    FeeSaveComponent,
    StudentFeeListComponent,
    StudentFeeAssignComponent
  ],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)
  ],
  exports: [
    ExpenseCategoryListComponent,
    ExpenseCategorySaveComponent,
    RevenueCategoryListComponent,
    RevenueCategorySaveComponent,
    ExpenseListComponent,
    ExpenseSaveComponent,
    RevenueListComponent,
    RevenueSaveComponent,
    FeeListComponent,
    FeeSaveComponent,
    StudentFeeListComponent,
    StudentFeeAssignComponent
  ]
})
export class FinancialModule { }
