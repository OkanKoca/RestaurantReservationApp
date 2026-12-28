// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// The login token stays on the server. This one is short-lived and only opens the notification hubs.
async function getHubToken() {
    var response = await fetch('/Users/HubToken', { method: 'POST' });
    if (!response.ok) throw new Error('Failed to get a notification token');

    return (await response.json()).token;
}
