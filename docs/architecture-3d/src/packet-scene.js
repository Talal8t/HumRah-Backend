import * as THREE from 'three';

// Both the tube and the packet use THIS curve in world coordinates, including local decisions.
export function packetRoute(source, destination) {
  const a = source.clone().add(new THREE.Vector3(0, 0.72, 0));
  const b = destination.clone().add(new THREE.Vector3(0, 0.72, 0));
  if (source.equals(destination)) {
    a.x -= 0.75;
    b.x += 0.75;
    return new THREE.CubicBezierCurve3(a, a.clone().add(new THREE.Vector3(-2, 4, -1)),
      b.clone().add(new THREE.Vector3(2, 4, -1)), b);
  }
  const control = a.clone().lerp(b, 0.5);
  control.y += Math.max(1.9, Math.min(5, a.distanceTo(b) * 0.34));
  return new THREE.QuadraticBezierCurve3(a, control, b);
}

export const componentColors = {
  'API Request Simulator':'#54abe5', AuthController:'#9983de', AuthSessionsController:'#9983de',
  BookingController:'#5ba4f1', TilesController:'#5ba4f1', LoginService:'#e79c65',
  AuthSessionService:'#e79c65', BookingService:'#e79c65', HumrahWriteCoordinator:'#bb86d4',
  MapTileService:'#4abac3', 'SQL Server':'#66b899', SignalR:'#d684a9',
  'ASP.NET Core Identity':'#9983de', HumrahIdentityDbContext:'#68afa2', JwtTokenService:'#a68bdc',
  customDbContext:'#68afa2', RouteMatchingService:'#e79c65', CostFinalizationService:'#e79c65',
  SeatAllocationService:'#e79c65', RemainingRideStops:'#e79c65', RideNotificationService:'#e79c65',
  NotificationService:'#e79c65', RealtimeService:'#d684a9', 'SQLite MBTiles':'#4abac3',
};
for (const name of ['ASP.NET endpoint routing','JWT middleware','Static file middleware','wwwroot/maps','Local map viewer','GlobalExceptionHandler','LocationsController','LocationService','SQLite locations.db','RoutingController','OsrmRoutingService','HttpClient','humrah-osrm','DistanceCalculator','OsrmStepReader','OSM PBF','Planetiler','Auxiliary sources','Vector features','Local map files','OSRM extract','Driving graph','OSRM partition','OSRM customize','LocationIndexBuilder','Program.cs','Service registration','OSM node','OSM way','CostAllocationService','RideRequestService','RideLifecycleService','RideMessagingService']) {
  componentColors[name]=/SQLite|files|PBF|graph|OSRM|Planetiler|wwwroot/.test(name)?'#5cb6a3':/Controller|middleware|routing/.test(name)?'#78a9da':'#cc9e72';
}
const up = new THREE.Vector3(0,1,0);
const direction = new THREE.Vector3(0.25,0.95,1.4).normalize();

export class PacketScene {
  constructor(scene, camera, controls, viewport, meshes, elements) {
    Object.assign(this, { camera, controls, viewport, meshes, elements });
    this.group = new THREE.Group();
    scene.add(this.group);
    this.route = new THREE.Mesh(new THREE.BufferGeometry(),new THREE.MeshBasicMaterial({color:0x67b8b3}));
    this.group.add(this.route);
    this.marker = new THREE.Group();
    const bright = new THREE.MeshBasicMaterial({color:0xffcf77});
    this.bead = new THREE.Mesh(new THREE.IcosahedronGeometry(0.28,1),bright);
    this.nose = new THREE.Mesh(new THREE.ConeGeometry(0.19,0.38,12),bright);
    this.nose.position.y = 0.32;
    this.marker.add(this.bead,this.nose);
    this.group.add(this.marker);
    this.arrow = new THREE.Mesh(new THREE.ConeGeometry(0.19,0.52,14),this.route.material);
    this.group.add(this.arrow);
    const ring = new THREE.TorusGeometry(0.28,0.055,8,24);
    this.ports = ['#79d7c9','#bda1ff'].map(color => {
      const m = new THREE.Mesh(ring,new THREE.MeshBasicMaterial({color}));
      m.rotation.x = Math.PI / 2;
      this.group.add(m);
      return m;
    });
    this.tmp = new THREE.Vector3();
    this.clear();
  }
  clear() {
    this.step = null;
    this.group.visible = false;
    for (const element of Object.values(this.elements)) element.hidden = true;
  }
  enter(step, progress) {
    this.step = step;
    this.group.visible = true;
    this.curve = packetRoute(this.meshes[step.from].position,this.meshes[step.to].position);
    this.route.geometry.dispose();
    this.route.geometry = new THREE.TubeGeometry(this.curve,48,0.055,7,false);
    const color = step.id.includes('fault') || step.id.includes('rollback') ? '#ff9b80' :
      step.tx === 'B' || step.tx === 'Retry' ? '#bba1ff' : '#ffd382';
    this.bead.material.color.set(color);
    this.elements.packet.style.setProperty('--packet-color',color);
    this.curve.getPointAt(0,this.ports[0].position);
    this.curve.getPointAt(1,this.ports[1].position);
    this.curve.getPointAt(0.72,this.arrow.position);
    this.arrow.quaternion.setFromUnitVectors(up,this.curve.getTangentAt(0.72));
    for (const element of Object.values(this.elements)) element.hidden = false;
    this.elements.to.hidden = step.from === step.to;
    this.elements.from.textContent = (step.from === step.to ? 'Local · ' : 'From · ') + step.from;
    this.elements.to.textContent = 'To · ' + step.to;
    this.elements.packet.dataset.from = step.from;
    this.elements.packet.dataset.to = step.to;
    this.elements.packet.dataset.start = this.ports[0].position.toArray().join(',');
    this.elements.packet.dataset.end = this.ports[1].position.toArray().join(',');
    this.fit();
    this.update(progress);
  }
  fit(resetDirection = false) {
    if (!this.step) return;
    const offset = resetDirection ? direction.clone() : this.camera.position.clone().sub(this.controls.target).normalize();
    const points = this.curve.getPoints(16);
    const box = new THREE.Box3().setFromPoints(points);
    const center = box.getCenter(new THREE.Vector3());
    // Leave screen space for the two component names and for the packet above the curve.
    const horizontal = new THREE.Vector3().crossVectors(up,offset).normalize();
    const vertical = new THREE.Vector3().crossVectors(offset,horizontal).normalize();
    const tanY = Math.tan(THREE.MathUtils.degToRad(this.camera.fov / 2)), tanX = tanY * this.camera.aspect;
    let distance = 9;
    for (const point of points) {
      const local = point.clone().sub(center), z = local.dot(offset);
      distance = Math.max(distance, z + (Math.abs(local.dot(horizontal)) + 2.1) / (tanX * 0.78),
        z + (Math.abs(local.dot(vertical)) + 2.0) / (tanY * 0.76));
    }
    this.controls.target.copy(center);
    this.camera.position.copy(center).addScaledVector(offset,distance);
    this.controls.update();
    this.camera.updateMatrixWorld();
  }
  project(element, world, verticalOffset) {
    const p = this.tmp.copy(world).project(this.camera);
    const { clientWidth:w, clientHeight:h } = this.viewport;
    const x = (p.x+1)*w/2, y = (1-p.y)*h/2;
    // Labels follow the camera projection. Leave the canvas entirely when their anchor is off screen.
    element.style.visibility = (p.z < -1 || p.z > 1 || x < 0 || y < 0 || x > w || y > h) ? 'hidden' : 'visible';
    const half = Math.min(element.offsetWidth/2 + 3,w/2);
    element.style.left = `${Math.max(half,Math.min(w-half,x))}px`;
    element.style.top = `${y+verticalOffset}px`;
  }
  update(progress) {
    if (!this.step || !this.group.visible) return;
    this.curve.getPointAt(progress,this.marker.position);
    this.marker.quaternion.setFromUnitVectors(up,this.curve.getTangentAt(progress));
    const {packet,from,to} = this.elements;
    packet.dataset.progress = String(progress);
    packet.dataset.world = this.marker.position.toArray().join(',');
    this.project(packet,this.marker.position,-11);
    this.project(from,this.ports[0].position,15);
    if (!to.hidden) this.project(to,this.ports[1].position,15);
  }
  hits(ray) {
    return this.group.visible && ray.intersectObjects(this.marker.children,false).length > 0;
  }
}
