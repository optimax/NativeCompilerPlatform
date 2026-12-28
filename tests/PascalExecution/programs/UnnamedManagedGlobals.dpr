program UnnamedManagedGlobals;
{ Global variables of a custom managed record, of a record and of a static array holding one, that the program never
  names, or names only in a routine nothing calls, beside named ones, as dcc64 37.0 initializes and finalizes them (TO-DO-PAS
  "Native Pascal: A Global of a Custom Managed Record the Program Never Names, as dcc64"): every one, of the program and of
  each unit, its interface's and its implementation's, of a unit nothing of which is named too, initialized in the order
  they are declared, a unit's before its initialization section, the program's after every unit's, and finalized in that
  order, the program's first, a unit's after its finalization section; a record's fields from the last. A global of a
  record type with a class constructor runs it, named or not, the class constructors before the globals, the class
  destructors after them. Every line is dcc64 37.0's output, at -$O- and -$O+ alike. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils,
  UnnamedManagedGlobalsLog,
  UnnamedManagedGlobalsUnit,
  UnnamedManagedGlobalsQuiet;

type
  TPair = record
    X: TR;
    Y: TR;
  end;

  TRC = record
    V: Integer;
    class constructor Create;
    class destructor Destroy;
    class operator Initialize(out Dest: TRC);
    class operator Finalize(var Dest: TRC);
  end;

  TRD = record
    V: Integer;
    class constructor Create;
    class destructor Destroy;
    class operator Initialize(out Dest: TRD);
    class operator Finalize(var Dest: TRD);
  end;

  TBox<T> = record
    Item: T;
    Inner: TR;
  end;

class constructor TRC.Create;
begin
  Note('ccC');
end;

class destructor TRC.Destroy;
begin
  Note('cdC');
end;

class operator TRC.Initialize(out Dest: TRC);
begin
  Dest.V := 7;
  Note('IC');
end;

class operator TRC.Finalize(var Dest: TRC);
begin
  Note('FC' + IntToStr(Dest.V));
end;

class constructor TRD.Create;
begin
  Note('ccD');
end;

class destructor TRD.Destroy;
begin
  Note('cdD');
end;

class operator TRD.Initialize(out Dest: TRD);
begin
  Dest.V := 8;
  Note('ID');
end;

class operator TRD.Finalize(var Dest: TRD);
begin
  Note('FD' + IntToStr(Dest.V));
end;

var
  A, B, C: TR;
  D: Integer;
  E: TR;
  H: THolder;
  Arr: TArr;
  F: TR;
  P: TPair;
  G: TR;
  RC: TRC;
  RD: TRD;
  Box: TBox<Integer>;

procedure NeverCalled;
begin
  F.V := 5;
end;

begin
  try
    Show('start');
    A.V := A.V + 1;
    E.V := E.V + 2;
    UB.V := UB.V + 3;
    RD.V := RD.V + 4;
    Note('used' + IntToStr(A.V) + ',' + IntToStr(E.V) + ',' + IntToStr(UB.V) + ',' + IntToStr(RD.V));
    Show('main');
  except
    on Ex: Exception do WriteLn('Exception ', Ex.ClassName, ': ', Ex.Message);
  end;
end.

(* Libraries: UnnamedManagedGlobalsLog UnnamedManagedGlobalsUnit UnnamedManagedGlobalsQuiet *)

(* Output:
start: I10 I20 I30 I40 I50 I60 I70 init Unit I80 I90 ccC ccD I100 I110 I120 I130 I140 I150 I160 I170 I180 I190 I200 IC ID I210
main: used101,132,23,12
finalization: F101 F110 F120 F132 F140 F150 F160 F170 F190 F180 F200 FC7 FD12 F210 cdD cdC F80 F90 fin Unit F10 F23 F30 F40 F50 F60 F70
*)
