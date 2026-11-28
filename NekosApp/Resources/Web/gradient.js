const img = document.querySelector('img');
const loader = document.querySelector('.loader');
const container = document.querySelector('.image-container');
const zoomIndicator = document.querySelector('.zoom-indicator');

let scale = 1;
let translateX = 0, translateY = 0;
let isDragging = false;
let startX = 0, startY = 0;
let indicatorTimeout;

const MIN_SCALE = 1;
const MAX_SCALE = 5.5;
const ZOOM_STEP = 0.15;
const TRANSITION_SMOOTH = 'transform 0.2s cubic-bezier(0.25, 0.46, 0.45, 0.94)';
const TRANSITION_RESET = 'transform 0.3s cubic-bezier(0.25, 0.46, 0.45, 0.94)';

const updateTransform = () => img.style.transform = `translate(${translateX}px, ${translateY}px) scale(${scale})`;

const showZoomIndicator = () => {
	zoomIndicator.textContent = `${Math.round(scale * 100)}%`;
	zoomIndicator.classList.add('visible');
	clearTimeout(indicatorTimeout);
	indicatorTimeout = setTimeout(() => zoomIndicator.classList.remove('visible'), 1200);
};

const resetZoom = () => {
	scale = 1;
	translateX = translateY = 0;
	img.style.transition = TRANSITION_RESET;
	updateTransform();
	setTimeout(() => img.style.transition = TRANSITION_SMOOTH, 300);
	showZoomIndicator();
};

container.addEventListener('wheel', e => {
	e.preventDefault();

	const rect = container.getBoundingClientRect();
	const mouseX = e.clientX - rect.left;
	const mouseY = e.clientY - rect.top;
	const oldScale = scale;

	scale = Math.max(MIN_SCALE, Math.min(MAX_SCALE, scale + (e.deltaY > 0 ? -ZOOM_STEP : ZOOM_STEP)));

	if (scale !== oldScale) {
		const centerX = rect.width / 2;
		const centerY = rect.height / 2;
		const imgX = (mouseX - centerX - translateX) / oldScale;
		const imgY = (mouseY - centerY - translateY) / oldScale;

		translateX = mouseX - centerX - imgX * scale;
		translateY = mouseY - centerY - imgY * scale;
		updateTransform();
		showZoomIndicator();
	} else if (scale === MIN_SCALE) {
		translateX = translateY = 0;
		updateTransform();
	}
}, { passive: false });

const handleMouseMove = e => {
	const deltaX = e.clientX - startX;
	const deltaY = e.clientY - startY;
	translateX += deltaX;
	translateY += deltaY;
	startX = e.clientX;
	startY = e.clientY;
	img.style.transition = 'none';
	updateTransform();
};

const handleMouseUp = () => {
	isDragging = false;
	container.classList.remove('dragging');
	img.style.transition = TRANSITION_SMOOTH;
	document.removeEventListener('mousemove', handleMouseMove);
	document.removeEventListener('mouseup', handleMouseUp);
};

container.addEventListener('mousedown', e => {
	if (scale > MIN_SCALE) {
		e.preventDefault();
		isDragging = true;
		startX = e.clientX;
		startY = e.clientY;
		container.classList.add('dragging');
		document.addEventListener('mousemove', handleMouseMove);
		document.addEventListener('mouseup', handleMouseUp);
	}
});

container.addEventListener('dblclick', () => scale !== MIN_SCALE && resetZoom());

document.addEventListener('keydown', e => {
	if ((e.ctrlKey || e.metaKey) && e.key === '0') {
		e.preventDefault();
		resetZoom();
	}
});

img.addEventListener('load', () => {
	loader.classList.add('hidden');
	img.classList.add('loaded');
	loader.addEventListener('transitionend', () => loader.remove(), { once: true });
});
