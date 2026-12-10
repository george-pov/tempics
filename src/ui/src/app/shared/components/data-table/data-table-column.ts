export interface DataTableColumn<Row extends object> {
  readonly key: Extract<keyof Row, string>;
  readonly header: string;
}
