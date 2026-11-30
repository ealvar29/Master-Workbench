// Shared by service-worker.js (development) and service-worker.published.js (production).
// Runs even when no tab is open: the browser wakes the service worker when a push arrives.

self.addEventListener('push', event => {
    const data = event.data ? event.data.json() : {};
    event.waitUntil(self.registration.showNotification(data.title || 'Master Workbench', {
        body: data.body,
        icon: 'icon-192.png',
        badge: 'icon-192.png',
        tag: data.tag,           // same tag replaces an older notification instead of stacking
        data: { url: data.url || '/' },
    }));
});

self.addEventListener('notificationclick', event => {
    event.notification.close();
    const url = new URL(event.notification.data?.url || '/', self.location.origin).href;

    event.waitUntil((async () => {
        const windows = await clients.matchAll({ type: 'window', includeUncontrolled: true });
        const existing = windows.find(w => w.url.startsWith(self.location.origin));
        if (existing) {
            await existing.focus();
            return existing.navigate(url);
        }
        return clients.openWindow(url);
    })());
});
