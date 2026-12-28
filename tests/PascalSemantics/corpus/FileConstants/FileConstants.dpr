program FileConstants;
{ Typed constants and initialized variables of file types, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: A Typed
  Constant of a File Type Refused as dcc64"): a value given to a file, Text, file or file of T, of any form, to a record
  constant's file field and to an array constant's element of a file type, E2071 at it (an array constant's first element,
  an empty () of an array of files itself), the rest of its constant unread; a record constant that gives no value to its
  record's file fields, and an array constant of such records, taken. }
{$APPTYPE CONSOLE}
type
  TIntFile = file of Integer;
  TRec = record
    A: Integer;
    F: file;
    G: Text;
  end;
  TRec2 = record
    T: Text;
  end;
  TRec3 = record
    R: TRec2;
    B: Integer;
  end;
  TArr = array[0..1] of TIntFile;
  TArrRec = array[0..1] of TRec;

const
  C1: file of Integer = ();
  C2: Text = ();
  C3: file = ();
  C4: TIntFile = ();
  C5: TRec = (A: 1);
  C6: TRec2 = ();
  C7: TArr = ((), ());
  C8: file of Integer = 5;
  C9: Text = 'abc';
  C10: file = nil;
  C11: TRec = (A: 1; F: ());
  C12: TRec2 = (T: ());
  C13: TRec3 = (B: 2);
  C14: TRec3 = (R: (); B: 2);
  C15: TArrRec = ((A: 1), (A: 2));
  C16: TRec = ();
  C17: TArr = ();
  C18: TRec = (A: 1; F: 5; G: ());
  C19:
    Text
    =
    (
    );
  C20: TArr = (
    (),
    ()
  );

var
  V1: Text = ();
  V2: TRec = (A: 3);
  V3: file of Integer = ();

procedure Q;
const
  L1: Text = ();
  L2: TRec = (A: 4);
begin
  WriteLn(L2.A);
end;

begin
  WriteLn(C5.A, ' ', C13.B, ' ', C15[1].A, ' ', V2.A);
  Q;
end.
