# HumRah database upgrade - asaan wazahat

1. **SavedLocation / SavedRoute:** user apni jagah aur route save karta hai. Yeh ride publish ya seat reserve nahin kartay. UserId foreign key ownership rakhti hai; coordinates aur JSON ki checking ghalat input rokti hai.
2. **AuthSession / AuthRefreshToken:** har device ka session alag hota hai. Refresh token rotate hota hai aur database mein sirf hash rehta hai. Logout session revoke karta hai.
3. **PasswordRecovery:** pehle approve ki gayi offline recovery policy. Code aik dafa dikhaya jata hai; hash save hota hai. Code use honay aur password change ki transaction aik saath complete hoti hai.
4. **Vehicle:** type, active/deactivated/removed state aur rowversion add hoti hai. Purani verified gaari aur historical rides preserve hoti hain. Legacy type NULL reh sakta hai; koi andaza laga kar photos attach nahin hotay.
5. **DriverDocument.VehicleId:** naya document apni gaari se link hota hai. Composite foreign key VehicleId aur UserId dono check karti hai, is liye doosray user ki gaari se document link nahin hota.
6. **RideMessage.ClientMessageId:** nullable UUID puranay messages ko compatible rakhta hai. Naye messages mein sender aur UUID ki unique protection timeout retry par duplicate message ko rokti hai.
7. **ShareRide:** pehle wali table reuse hoti hai; BookingId aur IncludeOwnLocation add hotay hain. Expiry, revoke aur participant checks service mein hotay hain. JourneyShare naam ki duplicate table nahin banti.
8. **Unique indexes:** aik seat ka aik ride mein duplicate number, duplicate active request, membership aur stop order jaisay masail roktay hain. Poora column order/direction/filter verify hota hai, sirf index ka naam nahin.
9. **Driver preferences:** Music allowed aur Pets allowed ki approved Boolean reference definitions add hoti hain. Existing conflicting metadata overwrite nahin hota; execution rukta hai.
10. **Transactions:** agar stage fail ho to us transaction ka kaam rollback hota hai. Pehle restored copy par exact script chalti hai. Backup, matching source/config aur private uploads recovery checkpoint ka hissa hain.

## Database First
SQL Server asal schema hai. customDbContext aur Identity context ki existing mappings ko verify karna hai; poora scaffold overwrite aur EF migrations istemal nahin hotay.

## Execution files
01 upgrade karta hai; 02 sirf verification queries chalata hai. Upgrade script sqlcmd TargetCatalog variable use karta hai taake wohi exact bytes rehearsal aur main par chal sakein. Har stage apni transaction rakhti hai; agar main par koi stage fail ho to application activate nahin karni aur state ko review karna hai. Script dobara blindly run na karein.

## Status
Live execution, preservation, backup aur rehearsal ka asal result consolidated report mein likha jayega. Yeh explanation apne aap successful migration ka saboot nahin.
