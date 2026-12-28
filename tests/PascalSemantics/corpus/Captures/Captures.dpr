program Captures;

{ Anonymous methods and procedural types (TO-DO-PAS "Native Pascal: Anonymous Methods and Method Pointers"): a var or out
  parameter and a function's Result around an anonymous method cannot be captured (E2555), once where a nested one
  uses it, its own and its anonymous method's locals can; an anonymous
  method converts to a reference to type of its signature only (E2010 for another signature, a plain procedural type
  or a method pointer); types of one name and different numbers of type parameters (TProc, TProc<T>), as SysUtils
  declares them, each named by its own. dcc64 37.0 reports E2555 only where no error came before the anonymous method,
  nor the nested one's (TO-DO-PAS "Native Pascal: E2555 Only in the First Anonymous Method That Has One"; the corpus's
  AnonymousCaptureOrder), and no E2010 of an anonymous method after an error (the corpus's AnonymousAfterError). }

uses
  SysUtils;

type
  TIntFunc = reference to function(X: Integer): Integer;
  TPlain = procedure;
  TMethod = procedure of object;
  TPair = record end;
  TPair<T> = record
    First, Second: T;
  end;

function Make(var V: Integer; out O: Integer; C: Integer): Integer;
var
  P: TProc;
begin
  P := procedure
    var
      Own: Integer;
      Inner: TProc;
    begin
      V := 1;
      O := 2;
      Result := C;
      Own := C;
      Inner := procedure
        begin
          Own := V;
        end;
    end;
  Result := 0;
end;

var
  F: TIntFunc;
  Q: TPlain;
  M: TMethod;
  Show: TProc<Integer>;
  Pair: TPair<string>;
begin
  F := function(X: Integer): Integer begin Result := X; end;
  F := function(X: string): Integer begin Result := 0; end;
  Q := procedure begin end;
  M := procedure begin end;
  Show := procedure(N: Integer) begin Pair.First := 'x'; end;
  Show := procedure(N: string) begin end;
end.
