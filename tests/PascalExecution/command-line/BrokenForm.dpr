program BrokenForm;

(* A form file that is not one: NP0005 with its line (TO-DO-PAS "npas: Resources of {$R} Directives"). *)

{$APPTYPE CONSOLE}

{$R BrokenForm.dfm}

begin
  Writeln('never built');
end.
