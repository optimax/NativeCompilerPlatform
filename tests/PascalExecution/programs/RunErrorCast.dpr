program RunErrorCast;
{ An as with a class the object is not of, in a program without SysUtils (TO-DO-PAS "Native Pascal: Runtime Errors
  Without SysUtils"): runtime error 219, Delphi's System's invalid cast, which halts the program. }
type
  TAnimal = class
  end;

  TDog = class(TAnimal)
  end;

  TCat = class(TAnimal)
  end;

var
  Animal: TAnimal;
  Dog: TDog;
begin
  Animal := TDog.Create;
  Dog := Animal as TDog;
  WriteLn('a dog: ', Dog.ClassName);
  Animal.Free;
  Animal := TCat.Create;
  Dog := Animal as TDog;
  WriteLn('not reached ', Dog.ClassName);
end.
(* Output:
a dog: TDog
Runtime error 219 at 00007FF69EE3F5F6
*)
(* ExitCode: 219 *)
