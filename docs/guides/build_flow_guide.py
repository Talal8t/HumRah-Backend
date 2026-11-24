import json,re,os
from pathlib import Path
from docx import Document
from docx.shared import Inches,Pt,RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT,WD_CELL_VERTICAL_ALIGNMENT
root=Path(r'D:/fyp_Humrah/fyp_Humrah')
out=Path(r'D:/fyp_Humrah/docs/guides')
sections=json.loads((out/'flow-content.json').read_text())
doc=Document()
sec=doc.sections[0]
sec.page_width=Inches(8.27);sec.page_height=Inches(11.69)
sec.top_margin=Inches(.7);sec.bottom_margin=Inches(.7);sec.left_margin=sec.right_margin=Inches(.78)
for style in ['Normal','Title','Subtitle','Heading 1','Heading 2','Heading 3']:
 s=doc.styles[style];s.font.name='Calibri';s.font.color.rgb=RGBColor(0,0,0)
doc.styles['Normal'].font.size=Pt(11)
doc.styles['Normal'].paragraph_format.line_spacing=1.12
doc.styles['Normal'].paragraph_format.space_after=Pt(7)
for n,size in [('Title',28),('Heading 1',17),('Heading 2',12)]:
 doc.styles[n].font.size=Pt(size)
 doc.styles[n].paragraph_format.keep_with_next=True
doc.core_properties.title='HumRah Har Request Ka Mukammal Flow Aur Mechanism'
doc.core_properties.subject='Roman Urdu technical study guide'
doc.core_properties.author='HumRah FYP'
doc.add_paragraph('HumRah Har Request Ka Mukammal Flow Aur Mechanism','Title')
doc.add_paragraph('Roman Urdu technical guide aur FYP viva ki tayari','Subtitle')
doc.add_paragraph('Routing se matching tak aur request se booking live journey settlement aur history tak')
doc.add_paragraph('23 November 2026')
doc.add_heading('Is guide se kya samajh aayega',1)
doc.add_paragraph('Is guide ka maqsad HumRah ke current Flutter aur ASP.NET Core source mein request ka asal safar samjhana hai. Aap jaan sakein ge ke button dabane ke baad kaunsa endpoint chalta hai, kaunsi service faisla karti hai, database mein kya save hota hai aur screen ko response kaise milta hai.')
doc.add_paragraph('Har working mechanism ke saath do misaalein hain. Behtareen surat mein valid inputs aur successful operation ka natija hai. Mushkil surat mein invalid input, race, network problem ya state conflict ka asar samjhaya gaya hai. Numeric misaalein samajhne ke liye hain. OSRM ki live returned distances aur waqti traffic values alag ho sakti hain.')
doc.add_paragraph('Request, approved quote, accepted booking, individual drop-off, overall ride completion aur final settlement alag stages hain. In ko alag samajhne se seat locking aur fare commitment dono saaf hote hain.')
doc.add_page_break()
doc.add_heading('Parhne ka tartib',1)
for i,s in enumerate(sections,1): doc.add_paragraph(f'{i:02d}  {s["title"]}')
doc.add_paragraph('Aakhir mein two Rider walkthrough, API route register, source method index, glossary aur troubleshooting checklist shamil hain.')
doc.add_page_break()
def para(label,body):
 p=doc.add_paragraph();p.add_run(label+'  ').bold=True;p.add_run(body)
for i,s in enumerate(sections,1):
 doc.add_heading(f'{i:02d} {s["title"]}',1)
 para('Request aur response ka flow',s['flow'])
 para('Mechanism aur zaroori rules',s['mechanism'])
 para('Misaal 1 Behtareen surat',s['best'])
 para('Misaal 2 Mushkil surat',s['worst'])
 p=doc.add_paragraph('Source  '+s['source']);p.paragraph_format.space_after=Pt(13)
 for r in p.runs:r.font.size=Pt(9);r.italic=True

doc.add_page_break()
doc.add_heading('Aik ride do Riders aur complete journey',1)
doc.add_paragraph('Yeh numeric walkthrough illustrative hai. Driver 30 km journey aur PKR 900 approved cost ke saath three seats publish karta hai. Route ke teen equal 10 km segments hain. Rider A pehle stop se doosre stop tak aur Rider B doosre segment se end tak travel karta hai. Neeche occupancy ko explicit rakha gaya hai.')
for text in [
'Pehli leg mein Driver aur A hain. Segment budget 300 hai. A ka share 150 hai.',
'Doosri leg mein Driver A aur B hain. Har occupant ka share 100 hai.',
'Teesri leg mein Driver aur B hain. B ka share 150 hai.',
'A ka total 250, B ka total 250 aur Driver residual 400 hai. Total 900 reconcile hota hai.',
'Har Rider alag RequestId leta hai aur apna server quote approve karta hai. Driver har acceptance par seats dobara check karta hai. A aur B ko alag BookingId aur assigned seats milti hain.',
'Driver ride start karke A aur B ke pickup arrival aur boarding ko unki respective bookings par record karta hai. A ke dropoff par sirf A Completed hota hai. B ke dropoff tak ride InProgress rehti hai.',
'Final destination aur terminal booking validation ke baad Driver ride complete karta hai. Separate settlement finalize action final amounts persist karti hai. History aur rating eligibility completion state se read hoti hai.'
]:doc.add_paragraph(text)
para('Mushkil surat','B ne 250 approve kiye lekin later recalculation us ka raw share 280 banati hai. Accepted commitment ko silently 280 nahi karna. Final cap 250 rehti hai aur excess Driver residual mein jata hai. Agar A cancel ho jaye to occupancy aur eligible settlement ko supported cancellation/finalization rules ke mutabiq dobara calculate karna hota hai.')

doc.add_heading('Request aur state ki chain',1)
for text in [
'Discovery match → Pending request → Rider-approved quote → Driver acceptance → Confirmed booking',
'Ride Published → InProgress → Completed',
'Booking Confirmed → PickupArrived → Onboard → Completed',
'Request withdrawal ya rejection → terminal request. Predeparture confirmed cancellation → Cancelled booking aur seat release.',
'Quote RiderApproved → Locked at acceptance → Finalized through settlement. Completed ride aur Locked fare aik waqt par maujood ho sakte hain.'
]:doc.add_paragraph(text)
doc.add_heading('Practical failure aur algorithm complexity',1)
doc.add_paragraph('Is guide mein mushkil surat ka matlab operational failure ya edge case hai. Computer science ka worst-case running time alag concept hai. RouteMatchingService har candidate ki polyline segments par projection karti hai, is liye R candidate rides aur G geometry segments hon to bunyadi spatial kaam roughly R multiplied by G ke mutabiq barhta hai. Database prefilters candidate count kam karte hain. Seat selection inventory aur preferences ko scan aur sort karti hai. OSRM ki internal road-search complexity provider ka implementation detail hai. Network latency ko local loop complexity ke barabar nahi samajhna chahiye.')

def make_table(headers,rows,widths=None):
 table=doc.add_table(rows=1, cols=len(headers));table.alignment=WD_TABLE_ALIGNMENT.CENTER
 table.autofit=False
 for i,h in enumerate(headers):table.rows[0].cells[i].text=h
 repeat=OxmlElement('w:tblHeader');table.rows[0]._tr.get_or_add_trPr().append(repeat)
 for row in rows:
  cells=table.add_row().cells
  for i,value in enumerate(row):cells[i].text=str(value)
 for ri,row in enumerate(table.rows):
  for ci,cell in enumerate(row.cells):
   cell.vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
   if widths:cell.width=Inches(widths[ci])
   tcpr=cell._tc.get_or_add_tcPr()
   shade=OxmlElement('w:shd');shade.set(qn('w:fill'),'E7EBEF' if ri==0 else ('F5F7F9' if ri%2==0 else 'FFFFFF'));tcpr.append(shade)
   borders=OxmlElement('w:tcBorders')
   for edge in ['top','left','bottom','right']:
    el=OxmlElement('w:'+edge);el.set(qn('w:val'),'single');el.set(qn('w:sz'),'4');el.set(qn('w:color'),'D9D9D9');borders.append(el)
   tcpr.append(borders)
   margins=OxmlElement('w:tcMar')
   for edge in ['top','left','bottom','right']:
    el=OxmlElement('w:'+edge);el.set(qn('w:w'),'90');el.set(qn('w:type'),'dxa');margins.append(el)
   tcpr.append(margins)
   for p in cell.paragraphs:
    p.paragraph_format.space_after=Pt(3)
    p.paragraph_format.line_spacing=1.02
    for r in p.runs:r.font.size=Pt(8.5);r.bold=ri==0
 return table

doc.add_page_break();doc.add_heading('API request register',1)
doc.add_paragraph('Neeche current controller source ke HTTP actions hain. Base route aur action suffix ko mila kar URL banta hai. [controller] ka matlab class name se Controller lafz hata kar bacha hua naam hai. Braces route parameters hain. Is register mein route definition ka hawala hai. User-specific payload aur status rules upar working chapters mein samjhaye gaye hain.')
route_rows=[]
for file in sorted((root/'Controllers').glob('*.cs')):
 text=file.read_text(encoding='utf-8-sig');lines=text.splitlines()
 base=''
 for line in lines:
  m=re.search(r'\[Route\("([^"]+)"\)\]',line)
  if m:base=m.group(1).replace('[controller]',file.stem.replace('Controller',''));break
 for index,line in enumerate(lines):
  m=re.search(r'\[Http(Get|Post|Put|Patch|Delete)(?:\("([^"]+)"\))?\]',line)
  if not m:continue
  suffix=m.group(2) or ''
  full=suffix if suffix.startswith('api/') else '/'.join(x.strip('/') for x in [base,suffix] if x)
  route_rows.append((m.group(1).upper(),'/'+full,f'{file.stem}\nLine {index+1}'))
make_table(['HTTP','Route','Controller source'],route_rows,[.5,3.8,2.35])

doc.add_heading('Database records aur un ka kaam',1)
make_table(['Record','Is mein kya save hota hai'],[
('User','Identity contact, profile aur DriverVerified eligibility'),
('Vehicle','Owner, registration, capacity aur vehicle verification'),
('DriverDocument','User, document type, file path, status aur expiry'),
('RideShare','Driver journey, route geometry, distance, departure, cost aur state'),
('RideRequest','Rider ka requested pickup/dropoff, seats aur request state'),
('RideBooking','Accepted booking, confirmation aur actual pickup/dropoff times'),
('RideSeat','Ride seat number aur allocated BookingId'),
('Stopover','Ordered driver/rider pickup aur dropoff itinerary points'),
('RideCostCalculation','Approved maximum, locked/final amounts aur cost breakdown'),
('RideEvent','Lifecycle ya financial action ka audit record aur timestamp'),
('RideLiveStatus','Driver GPS position, sample times aur sharing state'),
('Rating','Reviewer, reviewed user, booking aur saved score/review'),
('RiderTripPlan','Rider planning ya saved route template fields')
],[1.5,5.15])
doc.add_paragraph('Entity aur database table ka exact mapping EF configuration mein hota hai. Kisi property ya column ko add karne se pehle Database First schema compatibility dekhni chahiye. Existing Working database ke records par destructive tests chalana munasib nahi.')

doc.add_heading('Source method index',1)
doc.add_paragraph('Yeh index important methods ko jaldi dhoondhne ke liye hai. Source paths backend project root se relative hain. Flutter paths D:/fyp ke andar lib se shuru hote hain. Source badalne par line numbers shift ho sakte hain.')
paths=[
'Services/Routing/OsrmRoutingService.cs','Services/Routing/BookingItineraryService.cs','Services/Routing/RequestItineraryPreviewService.cs',
'Services/Matching/RideMatching/RideMatchingService.cs','Services/Matching/RouteMatching/RouteMatchingService.cs',
'Services/Booking/RideRequest/RideRequestService.cs','Services/Booking/BookingManagement/BookingService.cs','Services/Booking/SeatAllocation/SeatAllocationService.cs',
'Services/CostSharing/CostEstimation/ItineraryFareCalculator.cs','Services/CostSharing/CostEstimation/RideQuoteService.cs','Services/CostSharing/CostAllocation/CostAllocationService.cs',
'Services/RideManagement/RideLifecycle/RideLifecycleService.cs','Services/RideManagement/RideLifecycle/RideLifecyclePolicy.cs',
'Services/Common/RideTracking/RideTrackingService.cs','Services/Common/RideTracking/RouteProgressService.cs','Services/Common/RideTracking/EtaService.cs',
'Services/CostSharing/CostFinalization/CostFinalizationService.cs','Services/CostSharing/CostFinalization/SettlementAllocation.cs','Services/Common/Ratings/RatingService.cs']
for path in paths:
 text=(root/path).read_text(encoding='utf-8-sig')
 found=[]
 for line in text.splitlines():
  if re.search(r'\b(class|record|interface|enum)\b', line): continue
  match=re.match(r'^[ \t]*(?:public|private|internal)[ \t]+(?:(?:static|async)[ \t]+)*[\w<>,?\[\].]+[ \t]+(?P<name>\w+)[ \t]*\(',line)
  if match and match.group('name') not in found: found.append(match.group('name'))
 doc.add_heading(Path(path).stem,2)
 doc.add_paragraph('Methods  '+', '.join(found))
 p=doc.add_paragraph(path)
 for r in p.runs:r.font.size=Pt(9)

doc.add_heading('Glossary aur viva ke seedhe jawab',1)
terms=[
('DTO','Request ya response ka structured data object.'),
('JWT','Signed access token jo current user ki pehchan deta hai.'),
('Ownership','Record par kaam karne ka haq us record ke user/Driver/Rider se verify karna.'),
('Geometry','Road path ke ordered coordinates.'),
('Projection','Point ka nearest polyline segment aur route order nikalna.'),
('Corridor','Route se allowed geometric offset.'),
('Detour','New itinerary ki road distance mein allowed extra travel.'),
('RowVersion','Record change hone par stale snapshot identify karne ki concurrency value.'),
('Transaction','Related database writes ko commit ya rollback karne ki boundary.'),
('Idempotency','Repeated supported action se duplicate business effect ko rokna.'),
('Quote','Rider ke liye previewed server contribution.'),
('Approved cap','Rider ki accepted maximum commitment.'),
('Locked fare','Booking acceptance par save hui fare commitment.'),
('Settlement','Completed travel ka final cost reconciliation.'),
('ETA','Estimated arrival waqt, jo available route durations par mabni hai.'),
('Stale fix','Aisi location jis ka sample waqt allowed freshness se purana ho.'),
('Polling','Interval ke baad server state ko dobara request karna.'),
('SignalR','Realtime push technology. Is guide ke current inspected ride flow mein registered live hub flow verify nahi hua.'),
('EF Core','C# entities ko SQL queries aur persisted records ke saath map karne ka framework.'),
('Database First','Existing database schema ko models aur mappings ke liye bunyad banana.')
]
make_table(['Lafz','Roman Urdu mein matlab'],terms,[1.35,5.3])
doc.add_heading('Manual testing ka mukammal checklist',1)
for text in [
'Dono authorized accounts se Login aur Profile read karein. Secrets ko screenshots ya logs mein expose na karein.',
'Driver route aur vehicle ke saath ride publish kare. RideId aur offered seats read back karein.',
'Rider matching, request, quote aur approval kare. Pending mein booking ID null aur approved amount expected ho.',
'Driver acceptance ke baad dono accounts BookingId, assigned seats aur locked fare compare karein.',
'Arrival ke baghair boarding, reverse route, unavailable seats aur cross-account access ko reject hota dekhein.',
'Driver start, arrive, board aur dropoff ke baad har account ka status reload karein.',
'GPS fresh sample, stale fix aur impossible jump ke accepted/rejected results alag verify karein.',
'App restart par active bookings aur seats recover karein. Completion par dono histories check karein.',
'Settlement finalize karke FinalAmount aur accepted cap compare karein. Rating read back aur duplicate rejection check karein.',
'Failure ko PASS na likhein. Tests ko PASS, FAIL, BLOCKED aur NOT RUN ke saath actual evidence ke mutabiq record karein.'
]:doc.add_paragraph(text,style='List Bullet')
footer=sec.footer.paragraphs[0];footer.alignment=WD_ALIGN_PARAGRAPH.RIGHT
r=footer.add_run('HumRah Flow Guide  |  ');r.font.size=Pt(9)
field=OxmlElement('w:fldSimple');field.set(qn('w:instr'),'PAGE');footer._p.append(field)
filename=out/'HumRah_Complete_Request_Flow_Roman_Urdu.docx'
# Word ke built-in Title style se inherited blue border hatao.
for style in doc.styles:
 if style.type == 1 and style._element.pPr is not None:
  for border in list(style._element.pPr.findall(qn('w:pBdr'))): style._element.pPr.remove(border)
for paragraph in doc.paragraphs:
 if paragraph._p.pPr is not None:
  for border in list(paragraph._p.pPr.findall(qn('w:pBdr'))): paragraph._p.pPr.remove(border)
title=doc.paragraphs[0]
borders=OxmlElement('w:pBdr')
for edge in ['top','bottom','left','right','between','bar']:
 edge_element=OxmlElement('w:'+edge);edge_element.set(qn('w:val'),'nil');borders.append(edge_element)
title._p.get_or_add_pPr().append(borders)
doc.save(filename)
print(str(filename));print('Chapters',len(sections),'Endpoints',len(route_rows),'Paragraphs',len(doc.paragraphs))
