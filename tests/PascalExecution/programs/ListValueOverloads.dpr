program ListValueOverloads;
{ A bracketed list among overloads where dcc64 37.0 ranks its elements by their values (TO-DO-PAS "Native Pascal: A
  Bracketed List Among Overloads Where dcc64 Ranks Its Values", its probes): a Boolean constant or condition given to a
  set of Boolean before a dynamic array of Boolean, a Boolean variable to the array; an untyped integer constant given to
  an open array of a type that holds it before a set, by its value among open arrays of integers (Byte before Integer,
  Integer before Int64 where it fits); an empty list to an open array before a dynamic array of its element type, to an
  open array of integers before one of reals, of a larger real before a smaller one, of an ancestor class before a
  descendant; [nil] to a descendant class's before its ancestor's. Written for these checks. }
{$APPTYPE CONSOLE}

type
  TBoolSet = set of Boolean;
  TBools = array of Boolean;
  TByteSet = set of Byte;
  TInts = array of Integer;
  TBase = class end;
  TDerived = class(TBase) end;

procedure TakeB(const S: TBoolSet); overload; begin Writeln('B set of Boolean'); end;
procedure TakeB(const A: TBools); overload; begin Writeln('B TBools ', Length(A)); end;
procedure TakeO(const S: TByteSet); overload; begin Writeln('O set of Byte'); end;
procedure TakeO(const A: array of Byte); overload; begin Writeln('O open Byte ', Length(A)); end;
procedure TakeI(const A: array of Integer); overload; begin Writeln('I open Integer ', Length(A)); end;
procedure TakeI(const A: array of Byte); overload; begin Writeln('I open Byte ', Length(A)); end;
procedure TakeL(const A: array of Int64); overload; begin Writeln('L open Int64 ', Length(A)); end;
procedure TakeL(const A: array of Integer); overload; begin Writeln('L open Integer ', Length(A)); end;
procedure TakeE(const A: array of Integer); overload; begin Writeln('E open Integer ', Length(A)); end;
procedure TakeE(const A: TInts); overload; begin Writeln('E TInts ', Length(A)); end;
procedure TakeR(const A: array of Double); overload; begin Writeln('R open Double ', Length(A)); end;
procedure TakeR(const A: array of Integer); overload; begin Writeln('R open Integer ', Length(A)); end;
procedure TakeF(const A: array of Single); overload; begin Writeln('F open Single ', Length(A)); end;
procedure TakeF(const A: array of Double); overload; begin Writeln('F open Double ', Length(A)); end;
procedure TakeC(const A: array of TDerived); overload; begin Writeln('C open TDerived ', Length(A)); end;
procedure TakeC(const A: array of TBase); overload; begin Writeln('C open TBase ', Length(A)); end;

var
  I: Integer;
  B: Byte;
  Flag: Boolean;

begin
  I := 1; B := 2; Flag := True;
  TakeB([True]);
  TakeB([True, False]);
  TakeB([I = 1]);
  TakeB([not Flag]);
  TakeB([Odd(I)]);
  TakeO([1]);
  TakeO([1, 2]);
  TakeO([200]);
  TakeO([1, B]);
  TakeI([1]);
  TakeI([255]);
  TakeI([256]);
  TakeI([-1]);
  TakeI([I]);
  TakeI([B]);
  TakeL([1]);
  TakeL([5000000000]);
  TakeL([I]);
  TakeE([]);
  TakeE([1]);
  TakeR([]);
  TakeR([1]);
  TakeF([]);
  TakeC([]);
  TakeC([nil]);
end.

(* Output:
B set of Boolean
B set of Boolean
B set of Boolean
B set of Boolean
B set of Boolean
O open Byte 1
O open Byte 2
O open Byte 1
O open Byte 2
I open Byte 1
I open Byte 1
I open Integer 1
I open Integer 1
I open Integer 1
I open Byte 1
L open Integer 1
L open Int64 1
L open Integer 1
E open Integer 0
E open Integer 1
R open Integer 0
R open Integer 1
F open Double 0
C open TBase 0
C open TDerived 1
*)
