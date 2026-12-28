program OpenArrayIndexHalt;
(* An open array parameter's index outside its bounds under {$R+} without SysUtils: runtime error 201, as dcc64 37.0's
  (TO-DO-PAS "Native Pascal: An Open Array's Index Checked Under {$R+}, as dcc64"). Written for these checks. *)

{$APPTYPE CONSOLE}
{$R+}

procedure Show(const A: array of Integer; I: Integer);
begin
  Writeln('A[', I, '] = ', A[I]);
end;

begin
  Show([7, 8, 9], 2);
  Show([7, 8, 9], 3);
  Writeln('not reached');
end.

(* Output:
A[2] = 9
A[3] = Runtime error 201 at 00007FF7CB6CF5C2
*)
(* ExitCode: 201 *)
