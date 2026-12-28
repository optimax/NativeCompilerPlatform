program MissingResource;

(* A resource file that is not there: F1026 (TO-DO-PAS "npas: Resources of {$R} Directives"). *)

{$APPTYPE CONSOLE}

{$R Missing.res}

begin
  Writeln('never built');
end.
